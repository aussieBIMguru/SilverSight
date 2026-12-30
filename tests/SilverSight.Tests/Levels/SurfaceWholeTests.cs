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

/// <summary>SURFACE in one life, from the helicopter to the bunker, the outposts in any order. It sends only the commands a person would.</summary>
internal sealed class SurfaceWholeRun
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Surface.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly BotSkill _skill;
    private readonly StringBuilder _log = new();
    private readonly bool _secret, _covert, _unhurt;
    private readonly string _order;
    private readonly float _phase;
    private string _stage = "the rope";

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="order">The outposts in the order they are taken: "wes" is west, east, south.</param>
    /// <param name="unhurt">Healed as it goes, to see that everything can be done.</param>
    /// <param name="pilot">Goes for the pilots, and not for the tanks.</param>
    public SurfaceWholeRun(string clearance, string skill, uint seed, string order, bool unhurt = false, bool pilot = false)
    {
        Sim = Bays.NewSim(Built, Surface.Bay, Difficulty.Find(clearance), seed: seed * 97u + 11u);
        (_secret, _covert, _unhurt, _order, _pilot, _phase) = (clearance != "agent", clearance == "covert", unhurt, order, pilot, seed * 1.7f);
        _skill = BotSkill.All.Single(one => one.Name == skill) with { Strafes = false };
        _bot = new LairFighter(Sim, _skill, seed)
        {
            PullsTheTrigger = true, SidestepsWhenStuck = true, AfterStep = After, AlsoFights = AtWhatFlies, FightsWhen = () => !Dry, EngageMetres = skill == "near-perfect" ? 45f : skill == "good" ? 30f : 22f,
        };
    }

    private readonly bool _pilot;

    public GameSim Sim { get; }

    /// <summary>Everything put on the screen, in order, and when.</summary>
    public List<(double At, string Line)> Shown { get; } = [];

    /// <summary>Called after every step, for a test that wants to watch.</summary>
    public Action? Watch { get; set; }

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        bool through = Down() && _order.All(Outpost) && LastHelicopter() && Stand() && Inside();
        string end = through ? "won" : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{_order}: {end} after {Sim.Seconds:0} s at {Sim.Player.Position:0.0} [sent for {Sim.ReinforcementsSent}, door gun {Sim.DoorGunHurt:0}]{_log}";
    }

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, helicopters {string.Join(' ', Enumerable.Range(0, 4).Select(Sim.HelicopterDoing))}, sleds {string.Join(' ', Enumerable.Range(0, Surface.Machines).Select(i => $"{Sim.SledAt(i).Stage} {Sim.SledAt(i).At:0.0}"))}, bodies {string.Join(' ', Sim.Guards.All.Where(guard => Vector3.Distance(Sim.Figures.States[guard.Figure].Position, Sim.Player.Position) < 4f && !Sim.Figures.States[guard.Figure].Absent).Select(guard => $"{Sim.Figures.States[guard.Figure].Position:0.0}{(Sim.Figures.States[guard.Figure].IsDown ? "down" : "up")}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}";

    private void After()
    {
        Watch?.Invoke();
        Shown.AddRange(Sim.Messages.Select(line => (Sim.Seconds, line)));
        if (_unhurt)
        {
            Sim.Vitals.Heal(100f);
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

    private static bool HasRounds(WeaponSlot slot) => slot.Definition.Kind == WeaponKind.Gun && slot.Magazine + slot.Reserve > 0;

    private bool Dry => !Sim.Weapons.Slots.Any(HasRounds);

    private static float Ground(float x, float z, float near)
    {
        // Over the highest of the swells, and under the top of the rooms.
        int room = Built.FindRoom(new Vector3(x, 3f, z));
        return room < 0 ? near : Built.Rooms[room].FloorAt(new Vector2(x, z));
    }

    /// <summary>The gun with the most in it: a rifle's rounds are worth more than a pistol's, and a grenade is not for walking about with.</summary>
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

        for (int i = 0; i < 180 && slot >= 0 && !Sim.PlayerDead && !(Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            Sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
            After();
        }
    }

    private bool Fight(float floor, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Arm();
            if ((!_bot.GoTo(x, z, 120f, floor) || !Scavenge(floor) || !_bot.GoTo(x, z, 60f, floor)) && !WreckOn(x, z))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>What is left of a snowmobile lies on the very spot it was going to, which is nothing to somebody with eyes: near enough will do.</summary>
    private bool WreckOn(float x, float z) => !Sim.PlayerDead && Vector2.Distance(new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z), new Vector2(x, z)) < 3f
        && Enumerable.Range(0, Surface.Machines).Select(Sim.SledAt).Any(sled => sled.Stage == SledStage.Wrecked && Vector2.Distance(new Vector2(sled.At.X, sled.At.Z), new Vector2(x, z)) < 1.7f);

    private bool Over(params (float X, float Z)[] way) => way.All(to => Fight(Ground(to.X, to.Z, 1.4f), to));

    /// <summary>Short of rounds, it goes for what somebody near by has dropped.</summary>
    private bool Scavenge(float floor)
    {
        for (int tries = 0; tries < 4 && !Sim.PlayerDead && Sim.Weapons.Slots.Sum(slot => slot.Definition.Kind == WeaponKind.Gun ? slot.Magazine + slot.Reserve : 0) < 130; tries++)
        {
            Vector3 me = Sim.Player.Position;
            Vector3[] guns = [.. Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There && MathF.Abs(gun.Position.Y - floor) < 1.6f && Vector3.Distance(gun.Position, me) < 24f).Select(gun => gun.Position).OrderBy(at => Vector3.Distance(at, me))];
            if (guns.Length == 0)
            {
                break;
            }

            _bot.GoTo(guns[0].X, guns[0].Z, 10f, Ground(guns[0].X, guns[0].Z, floor));
            Arm();
        }

        return !Sim.PlayerDead;
    }

    /// <summary>A snowmobile's driver, or a helicopter's tank or pilot, whichever is in view and near enough.</summary>
    private PlayerCommand? AtWhatFlies()
    {
        if (Dry || Sim.RopingIn)
        {
            return null;
        }

        Vector3? mark = null;
        float nearest = 60f;
        for (int i = 0; i < Built.Def.Helicopters.Count; i++)
        {
            if (Sim.HelicopterDoing(i) != HelicopterStage.Attacking)
            {
                continue;
            }

            foreach (int side in (int[])[-1, 1])
            {
                Vector3 at = Sim.HelicopterPoint(i, _pilot ? GameSim.PilotSeat : GameSim.TankPlace with { X = GameSim.TankPlace.X * side });
                if (Vector3.Distance(at, Sim.ViewEye) is float far && far < nearest && Built.HasLineOfSight(Sim.State, Sim.ViewEye, at, Sim.Player.Room))
                {
                    (nearest, mark) = (far, at);
                }
            }
        }

        if (mark is not Vector3 to || Sim.Weapons.Current is null)
        {
            return null;
        }

        if (Sim.Weapons.Phase == WeaponPhase.Ready && !HasRounds(Sim.Weapons.Current))
        {
            return PlayerCommand.Idle with { SelectWeapon = Enumerable.Range(0, Sim.Weapons.Slots.Count).First(slot => HasRounds(Sim.Weapons.Slots[slot])) + 1 };
        }

        // Its aim wanders by as much as it does on a man.
        float off = _skill.AimErrorDegrees * MathF.PI / 180f, turn = (float)Sim.Seconds * 1.9f + _phase, most = _skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        Vector3 along = Vector3.Normalize(to - Sim.ViewEye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-along.X, -along.Z) + off * MathF.Sin(turn) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Asin(along.Y) + off * MathF.Cos(turn * 1.3f) - Sim.Player.Pitch;
        bool on = MathF.Abs(yaw) < 0.05f && MathF.Abs(pitch) < 0.05f;
        CommandButtons buttons = Sim.Weapons.Current.Magazine == 0 ? CommandButtons.Reload : on && (Sim.Weapons.Current.Definition.Mode == FireMode.Automatic || Sim.Seconds * 60.0 % 15.0 < 7.0) ? CommandButtons.Fire : CommandButtons.None;
        return new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), buttons);
    }

    private bool Down()
    {
        if (!_bot.Hold(20f, () => !Sim.RopingIn && Sim.Seconds > 1.0))
        {
            return false;
        }

        Next("the landing");
        Arm();
        _bot.Hold(14f, () => false);
        return !Sim.PlayerDead;
    }

    private bool Use(string device, Func<bool> until)
    {
        Vector3 at = Built.Def.Devices.Single(one => one.Id == device).Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, 60f, until);
    }

    private static readonly (float X, float Z) Vest = Built.Def.Items.Where(item => item.Id == "stores.vest").Select(item => (item.Position.X, item.Position.Z)).Single();

    private bool Outpost(char which)
    {
        int before = Sim.Mission.DevicesDealtWith(Sim, Surface.Relays);
        Next(which switch { 'w' => "the west outpost", 'e' => "the east outpost", _ => "the south outpost" });
        bool there = which switch
        {
            'w' => Over((40f, 66f), (31.4f, 55f)) && Fight(0f, (24.8f, 55f), (15f, 55f), (10.6f, 55f), (3.2f, 55f)),
            'e' => Over((110f, 66f), (118.6f, 55f)) && Fight(0f, (127f, 55f), (132.8f, 55f), (133.4f, 51.4f), (139.6f, 50f), (143f, 50.6f)) && (!_secret || (Fight(0f, (148.4f, 51f)) && Use(Surface.RunwaySpot, () => Done("planes"))))
                && Fight(0f, (146.6f, 51.4f), (143.9f, 57f), (143.9f, 60.2f), (143.9f, 67.7f)),
            _ => Over((75f, 95f)) && Fight(0f, (75f, 100f), (75f, 104.6f), (80f, 107.7f), (83.5f, 107.7f)) && Fight(Surface.ChamberY, (83.5f, 114.8f), (83.5f, 122.7f)),
        };
        if (!there || !Use(Surface.RelayDevices[which == 'w' ? 0 : which == 'e' ? 1 : 2], () => Sim.Mission.DevicesDealtWith(Sim, Surface.Relays) > before))
        {
            return false;
        }

        // Out again, and into whatever has come.
        bool outside = which switch
        {
            // By way of the stores, for the vest.
            'w' => Fight(0f, (10.6f, 55f), Vest, (24.8f, 55f), (31.4f, 55f)),
            'e' => Fight(0f, (143.9f, 60.2f), (143.9f, 57f), (143f, 50f), (139.6f, 50f), (132.8f, 48.5f), (129.8f, 51.6f), (125f, 51.6f), (125f, 55f), (118.6f, 55f)),
            _ => Fight(Surface.ChamberY, (83.5f, 114.6f)) && Fight(0f, (83.5f, 107.7f), (75f, 107.7f), (75f, 104.6f), (75f, 96f)),
        };
        if (!outside)
        {
            return false;
        }

        int done = before + 1;
        Restock();
        Next($"the field after {done}");
        if (!Over(which switch { 'w' => (46.5f, 60f), 'e' => (103.6f, 60f), _ => (75f, 83.6f) }) || (done == 1 && _covert && !Helicopter(1)) || (done == 2 && _secret && !Helicopter(2)))
        {
            return false;
        }

        // With nothing in the air to see to, what has come over the snow.
        _bot.Hold(done == 3 ? 1f : 16f, () => false);
        return !Sim.PlayerDead && (done != 1 || !_covert || Dump());
    }

    private int Rounds => Sim.Weapons.Slots.Sum(slot => slot.Definition.Kind == WeaponKind.Gun ? slot.Magazine + slot.Reserve : 0);

    /// <summary>Short of rounds, it goes to the box by the nearest outpost's door and presses it until it has plenty.</summary>
    private void Restock()
    {
        if (Rounds >= 120 || Sim.PlayerDead)
        {
            return;
        }

        Vector3 box = Surface.Cartridges.MinBy(at => Vector3.Distance(at, Sim.Player.Position)), stand = box + (box.Z > 90f ? new Vector3(0f, 0f, -0.9f) : new Vector3(box.X < 75f ? 0.9f : -0.9f, 0f, 0f));
        if (Over((stand.X, stand.Z)))
        {
            for (int press = 0; press < 6 && Rounds < 260; press++)
            {
                int had = Rounds;
                _bot.Use(box.X, box.Z, box.Y - Sim.Player.Position.Y, 2f, () => Rounds > had);
                _bot.Hold(0.2f, () => false);
            }
        }
    }

    /// <summary>In the open, until one of them is down.</summary>
    private bool Helicopter(int index)
    {
        string id = Built.Def.Helicopters[index].Id;
        for (int i = 0; i < 30 && !Sim.PlayerDead && !Done(id); i++)
        {
            _bot.Hold(8f, () => Done(id));
            if (!Done(id))
            {
                Restock();
                Over((i % 2 == 0 ? (71f, 66.6f) : (78.6f, 44.8f)));
            }
        }

        return Done(id);
    }

    private bool Dump()
    {
        Next("the fuel dump");
        if (!Over((112f, 26f), (120f, 9f)))
        {
            return false;
        }

        // Shoots the drums, which take the tank with them.
        for (int drum = 1; drum <= 4 && !Done("dump") && !Sim.PlayerDead; drum++)
        {
            int prop = Built.Def.Props.ToList().FindIndex(one => one.Id == $"dump.drum.{drum}");
            for (int i = 0; i < 600 && prop >= 0 && !Sim.State.PropGone[prop] && !Sim.PlayerDead; i++)
            {
                PropDef one = Built.Def.Props[prop];
                Vector3 to = Vector3.Normalize((one.Min + one.Max) / 2f - Sim.ViewEye);
                float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Asin(to.Y) - Sim.Player.Pitch;
                bool on = MathF.Abs(yaw) < 0.01f && MathF.Abs(pitch) < 0.01f && i % 15 < 7;
                Sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.1f, 0.1f), Math.Clamp(pitch, -0.1f, 0.1f), Sim.Weapons.Current is { Magazine: 0 } ? CommandButtons.Reload : on ? CommandButtons.Fire : CommandButtons.None), Step);
                After();
            }
        }

        return _bot.Hold(3f, () => Done("dump"));
    }

    private bool LastHelicopter()
    {
        Next("the last helicopter");
        return Helicopter(3);
    }

    private bool Stand()
    {
        Next("the stand");
        return !_secret || (Over((75f, 12.8f)) && _bot.Hold(Surface.WormWorksSeconds + 20f, () => Done("stand")));
    }

    private bool Inside()
    {
        Next("the great doors");
        return (Over((75f, 13f), (81f, -8f), (75f, -36f)) && _bot.Hold(30f, () => Sim.Doors.Phase(Door) == DoorPhase.Open) && _bot.GoTo(75f, -62f, 60f, 0f)) || Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    private static readonly int Door = Enumerable.Range(0, Built.Doors.Count).MinBy(door => Vector2.Distance((Built.Portals[Built.Doors[door]].A + Built.Portals[Built.Doors[door]].B) / 2f, Surface.GreatDoors));
}

/// <summary>The whole of SURFACE: that everything can be done in every order, and that it can be won.</summary>
public sealed class SurfaceWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent", "wes", false)]
    [InlineData("agent", "swe", true)]
    [InlineData("secret", "esw", false)]
    [InlineData("secret", "wse", true)]
    [InlineData("covert", "sew", false)]
    [InlineData("covert", "ews", true)]
    public void EverythingCanBeDone_InAnyOrder(string clearance, string order, bool pilot)
    {
        SurfaceWholeRun run = new(clearance, "near-perfect", 1u, order, unhurt: true, pilot);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Shown.Select(one => $"{one.At,5:0} {one.Line}")));
        Assert.True(end.Contains(": won", StringComparison.Ordinal), end);

        // Gavin's line, both halves of it straight after the planes, whatever else there was to say.
        string[] said = [.. run.Shown.Select(one => one.Line).Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) || line.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal))];
        int planes = Array.FindIndex(said, line => line.Contains("PLANES, ON THAT RUNWAY", StringComparison.Ordinal));
        Assert.True(planes >= 0 && said[planes + 1].Contains("HAVEN IS WHERE MERIDIAN", StringComparison.Ordinal) && said[planes + 2].Contains("WHERE THEY ARE TARGETING", StringComparison.Ordinal), string.Join("\n", said));

        // Told to stay alive only where there is a stand to make; and told of the doors on every clearance, once.
        Assert.Equal(clearance != "agent", run.Shown.Any(one => one.Line.Contains("DO STAY ALIVE", StringComparison.Ordinal)));
        Assert.Single(run.Shown, one => one.Line.Contains("DO WIPE YOUR FEET", StringComparison.Ordinal));
    }

    private static readonly string[] Orders = ["wes", "ews", "swe", "esw", "wse", "sew"];

    /// <summary>Four runs of each order, and every third of them goes for the pilots.</summary>
    [Theory]
    [InlineData("agent", "average", 24, 11)]
    [InlineData("secret", "good", 24, 6)]
    [InlineData("covert", "near-perfect", 24, 13)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new SurfaceWholeRun(clearance, player, (uint)n + 1u, Orders[n % Orders.Length], pilot: n % 4 == 3).Play());
        int won = ends.Count(end => end.Contains(": won", StringComparison.Ordinal));
        string lost = string.Join(", ", ends.Where(end => !end.Contains(": won", StringComparison.Ordinal)).GroupBy(end => end[5..end.IndexOf(" after ", StringComparison.Ordinal)]).OrderByDescending(group => group.Count()).Select(group => $"{group.Count()} {group.Key}"));
        string all = $"{clearance}/{player}: {won} of {runs}. Lost: {lost}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.Contains(": stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
