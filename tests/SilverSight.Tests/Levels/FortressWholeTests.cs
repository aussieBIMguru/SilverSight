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

/// <summary>FORTRESS in one life, from the boat to the boat, with everything its clearance asks done on the way. It sends only the commands a person would.</summary>
internal sealed class FortressWholeRun
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Fortress.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly bool _sample, _prisoners;
    private readonly StringBuilder _log = new();
    private readonly DroneGunDef[] _guns = Built.Def.Mission!.DroneGuns;
    private readonly float _turn;
    private string _stage = "the garden";

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="frozen">Whether everybody else stands still, and the guns with them.</param>
    public FortressWholeRun(string clearance, string skill, uint seed, bool frozen = false)
    {
        Sim = Bays.NewSim(Built, Fortress.Bay, Difficulty.Find(clearance), seed: seed * 89u + 5u);
        Sim.Guards.Frozen = frozen;
        (_sample, _prisoners) = (clearance != "agent", clearance == "covert");
        _turn = skill == "near-perfect" ? 0.12f : skill == "good" ? 0.08f : 0.05f;
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed)
        {
            PullsTheTrigger = true, SidestepsWhenStuck = true, AfterStep = After, AlsoFights = FightGuns, HoldsFireWhen = HoldsFire, FightsWhen = WillFight, EngageMetres = skill == "near-perfect" ? 40f : skill == "good" ? 26f : 18f,
        };
    }

    public GameSim Sim { get; }

    /// <summary>Everything put on the screen, in order; the radio's lines are among them.</summary>
    public List<string> Shown { get; } = [];

    /// <summary>When each line was shown.</summary>
    public List<double> ShownAt { get; } = [];

    /// <summary>The most men up and after the player at once.</summary>
    public int MostUp { get; private set; }

    /// <summary>What was taken by each sort of harm.</summary>
    public string Harm => $"drone guns broken {Sim.DroneGunsBroken}, sent for {Sim.ReinforcementsSent}, held fire {_bot.HeldFireSeconds:0} s, fought {_bot.FightSeconds:0} s";

    /// <summary>Called after every step, for a test that wants to watch.</summary>
    public Action? Watch { get; set; }

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheGarden() && TheGuns() && TheGenerators() && TheSteps() && TheHall() && TheHouse() && TheWall() && TheLab() && TheMainLab() && BackUp() && TheBoat() ? "won"
            : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath}; near by {StillUp()})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Y:0.0},{Sim.Player.Position.Z:0.0} [{Harm}]{_log}";
    }

    private string StillUp() => string.Join(", ", Sim.Guards.All.Select(guard => (guard.Figure, Body: Sim.Figures.States[guard.Figure]))
        .Where(one => !one.Body.IsDown && !one.Body.Absent && one.Body.Room >= 0 && Vector3.Distance(one.Body.Position, Sim.Player.Position) < 25f)
        .Select(one => $"{Built.Figures[one.Figure].Def.Id} in {Built.Rooms[one.Body.Room].Def.Id}"));

    /// <summary>What the doors round about are doing, for a run that has got stuck.</summary>
    private string DoorsNear() => string.Join(", ", Enumerable.Range(0, Built.Doors.Count).Select(door => (door, Portal: Built.Portals[Built.Doors[door]]))
        .Where(one => MathF.Abs(one.Portal.Sill - Sim.Player.Position.Y) < 1f && Vector2.Distance((one.Portal.A + one.Portal.B) / 2f, new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z)) < 6f)
        .Select(one => $"{one.Portal.Def.RoomA}-{one.Portal.Def.RoomB} {Sim.Doors.Phase(one.door)}{(Sim.State.DoorBarred[one.door] ? " barred" : "")}{(Sim.State.DoorLocked[one.door] ? " locked" : "")}"));

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, lift {Sim.Lift} at {Sim.LiftStop}, doors near by {DoorsNear()}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, near by {StillUp()}";

    private void After()
    {
        Watch?.Invoke();
        foreach (string line in Sim.Messages)
        {
            Shown.Add(line);
            ShownAt.Add(Sim.Seconds);
        }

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

    private bool Go(float floor, params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 90f, floor));

    private bool Use(string device, Func<bool> until, float seconds = 40f)
    {
        Vector3 at = Built.Def.Devices.Single(one => one.Id == device).Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, seconds, until);
    }

    private int _held;
    private double _movesOnUntil;

    /// <summary>With a tank behind him for a second and more, it stops standing there and goes on, for a better line.</summary>
    private bool WillFight()
    {
        if (_held > 60)
        {
            (_held, _movesOnUntil) = (0, Sim.Seconds + 1.2);
        }

        return Sim.Seconds >= _movesOnUntil && !Dry;
    }

    /// <summary>With not a round left there is nothing to stand still for: it goes on, and takes up the next gun it comes to.</summary>
    private bool Dry => !Sim.Weapons.Slots.Any(HasRounds);

    private bool HoldsFire()
    {
        bool holds = ATankIsInLine();
        _held = holds ? _held + 1 : 0;
        return holds;
    }

    /// <summary>Whether a round fired now would go into a tank, or near enough to one that nobody would risk it.</summary>
    private bool ATankIsInLine()
    {
        if (Sim.Player.Position.Y > Fortress.LabY + 3f || Sim.TanksShielded)
        {
            return false;
        }

        Vector3 from = Sim.ViewEye, along = Sim.Aim.Direction(Sim.Player.Yaw, Sim.Player.Pitch);
        foreach ((_, _, float x, float z) in Fortress.Tanks)
        {
            Vector3 to = new Vector3(x, from.Y, z) - from;
            float far = Vector3.Dot(to, along);
            if (far > 0f && far < 40f && (to - along * far).Length() < 1.3f && Built.HasLineOfSight(Sim.State, from, from + to * MathF.Max(0f, 1f - 1f / to.Length()), Sim.Player.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A drone gun that is out, in view and not a friend: turn to it, and fire once on it.</summary>
    private PlayerCommand? FightGuns()
    {
        if (Sim.Guards.Frozen || Dry)
        {
            return null;
        }

        for (int i = 0; i < _guns.Length; i++)
        {
            DroneGunState gun = Sim.DroneGuns[i];
            Vector3 at = Sim.DroneGunAt(i), to = at - Sim.ViewEye;
            if (gun.Friend || gun.Stage is DroneGunStage.Hidden or DroneGunStage.Emerging or DroneGunStage.Broken || to.Length() > 24f || !Built.HasLineOfSight(Sim.State, Sim.ViewEye, at, Sim.Player.Room))
            {
                continue;
            }

            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - Sim.Player.Pitch;
            bool on = MathF.Abs(yaw) < 0.03f && MathF.Abs(pitch) < 0.03f && (Sim.Weapons.Current is { Definition.Mode: FireMode.Automatic } || Sim.Seconds * 60.0 % 15.0 < 7.0);
            CommandButtons buttons = on ? CommandButtons.Fire : CommandButtons.None;
            if (Sim.Weapons.Current is { Magazine: 0, Reserve: > 0 })
            {
                buttons = CommandButtons.Reload;
            }

            PlayerCommand command = new(Vector2.Zero, Math.Clamp(yaw, -_turn, _turn), Math.Clamp(pitch, -_turn, _turn), buttons);
            if (Sim.Weapons.Current is null or { Magazine: 0, Reserve: 0 } or { Definition.Kind: not WeaponKind.Gun } && Sim.Weapons.Phase == WeaponPhase.Ready)
            {
                command = command with { SelectWeapon = Enumerable.Range(0, Sim.Weapons.Slots.Count).First(slot => HasRounds(Sim.Weapons.Slots[slot])) + 1 };
            }

            return command;
        }

        return null;
    }

    private static bool HasRounds(WeaponSlot slot) => slot.Definition.Kind == WeaponKind.Gun && slot.Magazine + slot.Reserve > 0;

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

            // And back again: what is done next is done from there.
            Scavenge(floor);
            if (!Go(floor, (x, z)))
            {
                return false;
            }
        }

        return true;
    }

    private void Scavenge(float floor)
    {
        for (int tries = 0; tries < 3 && !Sim.Guards.Frozen && Sim.Weapons.Slots.Sum(slot => slot.Definition.Kind == WeaponKind.Gun ? slot.Magazine + slot.Reserve : 0) < 90; tries++)
        {
            Vector3 me = Sim.Player.Position;
            Vector3[] guns = [.. Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There && MathF.Abs(gun.Position.Y - floor) < 1.2f && Vector3.Distance(gun.Position, me) < 14f).Select(gun => gun.Position).OrderBy(at => Vector3.Distance(at, me))];
            if (guns.Length == 0)
            {
                return;
            }

            _bot.GoTo(guns[0].X, guns[0].Z, 8f, floor);
            Arm();
        }
    }

    private bool TheGarden() => !_bot.Hold(0.5f, () => false) && Fight(Fortress.GardenY, (20f, 105f), (20f, 97f), (32f, 94f), (34f, 90f));

    private bool TheGuns()
    {
        Next("the guns");
        if (!Fight(Fortress.CourtY, (34f, 79.6f)) || (!Sim.Guards.Frozen && !Fight(Fortress.CourtY, (33.8f, 76f))))
        {
            return false;
        }

        return Fight(Fortress.CourtY, (30f, 75f), (26f, 75f), (21f, 73f), (16f, 71f), (7f, 67f));
    }

    private bool TheGenerators()
    {
        Next("the middle terrace");
        if (!Fight(Fortress.MiddleY, (6f, 57f), (12f, 51f), (20f, 52f), (30f, 49f), (38f, 49f), (42f, 45.6f), (43f, 49.4f), (49.6f, 49.2f)))
        {
            return false;
        }

        return Use(Fortress.MainSwitch, () => Done("power"));
    }

    private bool TheSteps()
    {
        Next("the front steps");
        if (!Fight(Fortress.MiddleY, (38f, 49f), (33.2f, 43f)) || !Fight(Fortress.VillaY, (33.2f, 33f), (28f, 31f)))
        {
            return false;
        }

        // Whoever is left of the five, wherever he has got to.
        for (int tries = 0; tries < 24 && !Done("clear") && !Sim.PlayerDead; tries++)
        {
            if (Sim.Guards.Frozen)
            {
                PutDown(Fortress.FrontGuards);
                break;
            }

            foreach (string id in Fortress.FrontGuards)
            {
                FigureState body = Sim.Figures.States[LairRun.Figure(Built, id)];
                if (!body.IsDown && !body.Absent && !_bot.GoTo(body.Position.X, body.Position.Z, 15f) && Sim.PlayerDead)
                {
                    return false;
                }
            }
        }

        return _bot.Hold(2f, () => Done("clear"));
    }

    /// <summary>With everybody standing still: each is stood beside and dealt with.</summary>
    private void PutDown(IReadOnlyList<string> who)
    {
        foreach (string id in who)
        {
            Sim.Figures.KnockOut(LairRun.Figure(Built, id), Sim.Seconds, Sim.Events);
        }
    }

    private bool TheHall()
    {
        Next("the front doors");
        if (!Fight(Fortress.VillaY, (30f, 25f), (27.6f, 22.4f)) || !_bot.Hold(60f, () => Sim.DoorsStormed))
        {
            return false;
        }

        // The team goes in first: that is what they are for.
        _bot.Hold(10f, () => false);
        return Fight(Fortress.VillaY, (20f, 20f), (20f, 13.4f), (26f, 13.6f), (30.3f, 13f));
    }

    private bool TheHouse()
    {
        Next("the house");
        if (!Fight(Fortress.VillaY, (30.3f, 3f), (34f, 0.8f), (39f, -1.6f), (39f, -6f), (34.4f, -13.6f), (28f, -11f), (16f, -11f), (12.6f, -7f), (4f, -12.6f), (0f, -12f), (-3f, -9f)))
        {
            return false;
        }

        Next("the study");
        return Fight(Fortress.VillaY, (-5f, -9.5f)) && _bot.Hold(3f, () => Done("drawing")) && Fight(Fortress.VillaY, (-9f, -15.4f));
    }

    private bool TheWall()
    {
        Next("the way back to the wall");
        if (!Fight(Fortress.VillaY, (0f, -12f), (4f, -12.6f), (12.6f, -7f), (16f, -11f), (28f, -11f), (34.4f, -13.6f), (44.6f, -9f)) || !Use(Fortress.Moulding, () => Done("way")))
        {
            return false;
        }

        return Ride(1);
    }

    /// <summary>Into the car, and to a stop.</summary>
    private bool Ride(int stop)
    {
        float y = stop == 1 ? Fortress.VillaY : Fortress.LabY;
        for (int tries = 0; tries < 6 && !Sim.PlayerDead; tries++)
        {
            if (Go(y, (47f, -10f), (49.9f, -10f)) && _bot.Hold(24f, () => Sim.LiftStop == stop && Sim.Lift == LiftStage.Arrived))
            {
                return true;
            }
        }

        return false;
    }

    private bool TheLab()
    {
        Next("the laboratory");
        if (!Fight(Fortress.LabY, (46f, -9.6f), (41f, -13f), (35.8f, -12.6f), (35.8f, -6f), (31.4f, -6f), (27f, -6f), (20f, -11.4f)))
        {
            return false;
        }

        if (_sample && (!Fight(Fortress.LabY, (20f, -16f), (20f, -18.7f)) || !_bot.Hold(3f, () => Done("sample")) || !Fight(Fortress.LabY, (20f, -11.4f))))
        {
            return false;
        }

        Next("the second laboratory");
        if (!Fight(Fortress.LabY, (15.4f, -10f), (11.8f, -9f), (11.8f, -2f), (7f, -1f), (4f, 0f)))
        {
            return false;
        }

        if (_prisoners)
        {
            for (int i = 0; i < Fortress.Cells.Count; i++)
            {
                float x = Fortress.CellDoors[i].X;
                if (!Fight(Fortress.LabY, (x, 4.4f), (x, 7.1f)) || !_bot.Use(x, 8f, 1.1f, 12f, () => Sim.People.All.Any(person => person.Def.Id == Fortress.Prisoners[i] && person.State == PersonState.Safe)))
                {
                    return false;
                }
            }

            if (!_bot.Hold(2f, () => Done("prisoners")) || !Fight(Fortress.LabY, (4f, 4f), (4f, 0.4f)))
            {
                return false;
            }
        }

        return Fight(Fortress.LabY, (1f, -4.6f), (-6.4f, -5.8f));
    }

    private bool TheMainLab()
    {
        Next("the main laboratory");
        return Fight(Fortress.LabY, (-11f, -6f), (-16f, -6f), (-24f, -5.4f), (-27.9f, -6f)) && Use(Fortress.Console, () => Done("hack"), 60f);
    }

    private bool BackUp()
    {
        Next("the way back through the laboratory");

        // The door has shut: there is nothing to do but hear them out until it opens.
        return _bot.Hold(2f, () => Sim.ShutIn) && _bot.Hold(50f, () => !Sim.ShutIn) && Fight(Fortress.LabY, (-16f, -6f), (-6f, -6f), (4f, -4.4f), (8f, -2f), (11.8f, -2f), (11.8f, -9f), (16f, -10f), (27f, -6f), (31.4f, -6f), (35.8f, -6f), (35.8f, -12.6f), (41f, -13f), (43f, -6f), (43f, 1f), (40f, 4.8f), (43f, 1f), (43f, -6f), (46f, -10f)) && Ride(0);
    }

    private bool TheBoat()
    {
        Next("the way back through the house");
        if (!Fight(Fortress.VillaY, (45f, -10f), (39f, -6f), (39f, -1.6f), (34f, 0.8f), (30.3f, 3f), (30.3f, 13f), (26f, 13.6f), (20f, 14f)))
        {
            return false;
        }

        Next("the way back down");
        return Fight(Fortress.VillaY, (20f, 21f), (28f, 31.4f), (33.2f, 33.6f)) && Fight(Fortress.MiddleY, (33.2f, 43f), (20f, 52f), (6f, 57f)) && Fight(Fortress.CourtY, (6f, 66f), (16f, 71f), (26f, 75f), (30f, 75f), (34f, 79.6f))
            && Fight(Fortress.GardenY, (34f, 90f), (23.4f, 97f), (20f, 105f)) && ((_bot.GoTo(20f, 115f, 60f, Fortress.JettyY) && _bot.GoTo(20f, 122.5f, 20f, Fortress.JettyY)) ||Sim.Mission.Outcome == MissionOutcome.Complete) && Sim.Mission.Outcome == MissionOutcome.Complete;
    }
}

/// <summary>The whole of FORTRESS, first with nobody shooting back and then with everybody.</summary>
public sealed class FortressWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        FortressWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Shown.Zip(run.ShownAt, (line, at) => $"{at,5:0} {line}")));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
    }

    [Theory]
    [InlineData("agent", "average", 24, 10)]
    [InlineData("secret", "good", 24, 8)]
    [InlineData("covert", "near-perfect", 24, 8)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new FortressWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
