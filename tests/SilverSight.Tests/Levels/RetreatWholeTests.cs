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

/// <summary>RETREAT in one life, from the cabin to the handshake, with everything its clearance asks done on the way. It sends only the commands a person would.</summary>
internal sealed class RetreatWholeRun
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Retreat.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly bool _boats, _mast;
    private readonly StringBuilder _log = new();
    private string _stage = "the holiday";

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="frozen">Whether everybody else stands still.</param>
    public RetreatWholeRun(string clearance, string skill, uint seed, bool frozen = false)
    {
        Sim = Bays.NewSim(Built, Retreat.Bay, Difficulty.Find(clearance), seed: seed * 89u + 5u);
        Sim.Guards.Frozen = frozen;
        (_boats, _mast) = (clearance != "agent", clearance == "covert");
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed)
        {
            // With nothing in its hands it does what it is told, and runs.
            PullsTheTrigger = true, AfterStep = After, EngageMetres = skill == "near-perfect" ? 45f : skill == "good" ? 26f : 18f, FightsWhen = Loaded,
        };
    }

    public GameSim Sim { get; }

    /// <summary>Everything said out loud, and everything put on the screen, in order.</summary>
    public List<string> Said { get; } = [];

    /// <inheritdoc cref="Said"/>
    public List<string> Shown { get; } = [];

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheHoliday() && TheWayBack() && TheTrack() && TheCove() && TheCaves() && TheStream() && TheHouse() && TheOffer() ? "won"
            : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : Sim.Mission.StateOf("staff") == ObjectiveState.Failed ? $"failed in {_stage}: one of the staff is dead" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}{_log}";
    }

    /// <summary>Everything done but the long room, with nobody shooting back, and the player at its door: for a test of what is behind it.</summary>
    public static RetreatWholeRun AtTheLastDoor(string clearance = "agent")
    {
        RetreatWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        Assert.True(run.ToTheLastDoor(), "did not get to the last door: " + run.State());
        return run;
    }

    /// <summary>Plays it as far as the door of the long room.</summary>
    public bool ToTheLastDoor() => TheHoliday() && TheWayBack() && TheTrack() && TheCove() && TheCaves() && TheStream() && TheHouse();

    /// <summary>The same up to the clearing, armed.</summary>
    public static RetreatWholeRun Armed(string clearance, bool frozen = true)
    {
        RetreatWholeRun run = new(clearance, "near-perfect", 1u, frozen);
        Assert.True(run.TheHoliday() && run.TheWayBack(), "did not get home: " + run.State());
        return run;
    }

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, {Sim.Devices.Charges} charges";

    /// <summary>Called after every step, for a test that wants to watch.</summary>
    public Action? Watch { get; set; }

    private void After()
    {
        Watch?.Invoke();
        Said.AddRange(Sim.Guards.Spoken.Where(line => line.Story).Select(line => line.Text));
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

    /// <summary>The ground slopes nearly everywhere, so each place is asked for at its own height.</summary>
    private bool Go(params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 60f, GroundAt(new Vector2(to.X, to.Z))));

    private float GroundAt(Vector2 plan) =>
        Built.Rooms.Where(room => room.ContainsPlan(plan)).Select(room => room.FloorAt(plan)).OrderBy(floor => MathF.Abs(floor - Sim.Player.Position.Y)).FirstOrDefault(Sim.Player.Position.Y);

    private bool Done(string objective) => Sim.Mission.StateOf(objective) == ObjectiveState.Done;

    private bool Use(string device, Func<bool> until, float seconds = 20f)
    {
        Vector3 at = Built.Def.Devices.Single(one => one.Id == device).Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, seconds, until);
    }

    /// <summary>Whether there is a round left in anything.</summary>
    private bool Loaded()
    {
        foreach (WeaponSlot slot in Sim.Weapons.Slots)
        {
            if (slot.Definition.Kind == WeaponKind.Gun && slot.Magazine + slot.Reserve > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A rifle if it has one, and the pistol if not.</summary>
    private void Arm()
    {
        int rifle = Sim.Weapons.SlotOf("kolt_varga_74"), slot = rifle >= 0 && Sim.Weapons.Slots[rifle].Magazine + Sim.Weapons.Slots[rifle].Reserve > 0 ? rifle : Sim.Weapons.SlotOf("wren9");
        for (int i = 0; i < 180 && slot >= 0 && !(Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            Sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
            After();
        }
    }

    /// <summary>Along the way, taking up whatever gun is best at each place.</summary>
    private bool Fight(params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Arm();
            if (!Go((x, z)))
            {
                return false;
            }

            if (!Sim.Guards.Frozen)
            {
                Scavenge();
            }
        }

        return true;
    }

    /// <summary>Short of rounds, it goes to the nearest gun somebody has dropped, as anybody would.</summary>
    private void Scavenge()
    {
        float near = Loaded() ? 16f : 40f;
        for (int tries = 0; tries < 3; tries++)
        {
            int rifle = Sim.Weapons.SlotOf("kolt_varga_74");
            if (rifle >= 0 && Sim.Weapons.Slots[rifle].Magazine + Sim.Weapons.Slots[rifle].Reserve >= 60)
            {
                return;
            }

            Vector3 me = Sim.Player.Position;
            Vector3[] guns = [.. Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There && Vector3.Distance(gun.Position, me) < near).Select(gun => gun.Position).OrderBy(at => Vector3.Distance(at, me))];
            if (guns.Length == 0)
            {
                // Nothing in reach and nothing left: it waits behind something for them to come close, and goes on.
                return;
            }

            _bot.GoTo(guns[0].X, guns[0].Z, 8f, GroundAt(new Vector2(guns[0].X, guns[0].Z)));
            Arm();
        }
    }

    private bool TheHoliday()
    {
        _bot.Hold(2f, () => false);
        return Go((62.6f, 44f), (59f, 48f), (52f, 54f), (44f, 57f), (36f, 52f), (30f, 47f), (22f, 45f), (14.4f, 45.9f)) && Use(Retreat.Wireless, () => Done("wireless"))
            && Go((15.4f, 44.9f), (15.3f, 43.2f)) && _bot.Use(Retreat.Chair.X, Retreat.Chair.Y, 0.9f, 5f, () => Sim.PlayerSeated) && _bot.Hold(Retreat.HolidaySeconds + 3f, () => Done("sit"));
    }

    private bool TheWayBack()
    {
        Next("the way back");
        return Go((18f, 40f), (28f, 34f), (36f, 30f), (44f, 34f), (51f, 38f), (58f, 40f), (62.6f, 44f), (68f, 45f), (71f, 46.4f), (74f, 46.4f), (74.4f, 45f), (74.4f, 47.6f), (73.7f, 48.6f)) && Done("armed");
    }

    private bool TheTrack()
    {
        Next("the clearing");
        if (!Fight((71f, 46.4f), (68f, 45f), (62.6f, 44f), (58f, 40f), (60f, 33f), (70f, 32f), (80f, 34f), (81f, 46f)))
        {
            return false;
        }

        Next("the track");
        return Fight((87f, 46f), (92f, 46f), (98f, 44f), (98f, 32f), (104f, 29f), (106.2f, 21f), (107.2f, 20.4f)) && (Sim.Devices.Charges >= 2 || _bot.Hold(1f, () => Sim.Devices.Charges >= 2))
            && Fight((112f, 30f), (125f, 32f), (131f, 33f), (144f, 33f));
    }

    private bool TheCove()
    {
        Next("the cove");
        if (!Fight((150f, 40f)))
        {
            return false;
        }

        if (_boats && (!Fight((152.6f, 55f), (157f, 60f), (155f, 72f), (155f, 81.8f)) || !Blow(0, Retreat.BoatCharges[0], (155f, 66f)) || !Fight((163f, 66f), (167f, 82.4f)) || !Blow(1, Retreat.BoatCharges[1], (163f, 64f))))
        {
            return false;
        }

        return Fight((163f, 46f), (175f, 46f), (185f, 46f));
    }

    /// <summary>Sets a charge on a thing and is somewhere else when it goes.</summary>
    private bool Blow(int boat, string spot, (float X, float Z) away)
    {
        int device = Built.Def.Devices.ToList().FindIndex(one => one.Id == spot);
        string prop = boat < 0 ? Retreat.Mast : Retreat.Boats[boat];
        int target = Built.Def.Props.ToList().FindIndex(one => one.Id == prop);
        return Use(spot, () => Sim.Devices.Status[device].Planted) && Go(away) && _bot.Hold(Retreat.FuseSeconds + 4f, () => Sim.State.PropGone[target]);
    }

    private bool TheCaves()
    {
        Next("the bridge");
        if (!Fight((191f, 43f), (193.4f, 40.9f), (203.6f, 40.9f), (208f, 42f)))
        {
            return false;
        }

        Next("the caves");
        if (!Fight((213f, 42f), (222f, 42f), (231f, 34f), (237f, 33f), (240.6f, 37f), (241f, 48f), (247f, 50f), (257f, 52f), (263f, 52f)))
        {
            return false;
        }

        Next("the ledge");
        if (!Fight((270f, 52f)))
        {
            return false;
        }

        // Up the path to the mast and back: one charge too few is the player's own affair, and there is another up there.
        return (!_mast || (Fight((278.5f, 46f), (278.5f, 29f), (271f, 28f), (270.5f, 21f), (274.4f, 14f), (276.9f, 12f), (273f, 13.2f)) && Blow(-1, Retreat.MastCharge, (271f, 27.6f))
            && Fight((278.5f, 29f), (278.5f, 46f)))) && Fight((281f, 51f));
    }

    private bool TheStream()
    {
        Next("the stream");
        if (!Fight((290f, 51f), (295f, 47f), (295.4f, 36f), (302f, 34f), (316f, 36f), (321f, 44f), (322f, 51f), (331f, 52f)))
        {
            return false;
        }

        Next("the great fall");
        return Fight((339f, 45f), (346f, 44f), (355f, 44f), (364.6f, 44f));
    }

    private bool TheHouse()
    {
        Next("the house");
        if (!Fight((368.6f, 44f), (371.6f, 44f), (371.6f, 39f), (371.6f, 35.6f)))
        {
            return false;
        }

        foreach (string one in Retreat.Staff)
        {
            Vector3 at = Built.Def.Figures.Single(figure => figure.Id == one).Position;
            Person held = Sim.People.All.Single(person => Built.Figures[person.Figure].Def.Id == one);
            if (!Fight((at.X + 1.3f, at.Z)) || !_bot.Use(at.X, at.Z, 1.2f, 15f, () => held.State != PersonState.Held))
            {
                return false;
            }
        }

        if (!_bot.Hold(3f, () => Done("staff")) || !Fight((371.6f, 36f), (371.6f, 44f), (375f, 44f)))
        {
            return false;
        }

        Next("the rooms");
        return Fight((378.4f, 44f), (381f, 45.4f), (386.6f, 48.5f), (388.4f, 48.5f), (391f, 48.7f), (394.4f, 49.6f), (400f, 49f), (400f, 45f), (401.8f, 42.6f), (401.8f, 38f), (402.3f, 36f), (404.7f, 36f), (406.5f, 39f), (407f, 44f));
    }

    private bool TheOffer()
    {
        Next("the long room");
        if (!Go((411.6f, 44f)) && !Sim.TakenBegun)
        {
            return false;
        }

        // Nothing it does makes any difference until there is a hand to shake; then it waits a little, and holds Use.
        for (int i = 0; i < 60 * 100 && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Sim.Step(Sim.HandOffered && i % 600 > 60 ? PlayerCommand.Idle with { Buttons = CommandButtons.Use } : PlayerCommand.Idle with { Move = new Vector2(0f, -1f), Buttons = CommandButtons.Fire }, Step);
            After();
        }

        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }
}

/// <summary>The whole of RETREAT, first with nobody shooting back and then with everybody.</summary>
public sealed class RetreatWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        RetreatWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Said) + "\n--\n" + string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);

        // Gavin's scene, in his order.
        int infamous = run.Said.FindIndex(line => line.StartsWith("The infamous Sparrow", StringComparison.Ordinal)), pressure = run.Said.FindIndex(line => line.Contains("pressure", StringComparison.Ordinal));
        int welcome = run.Said.FindIndex(line => line.StartsWith("Excellent. Welcome to the Meridian, Sparrow", StringComparison.Ordinal));
        Assert.True(infamous >= 0 && infamous < pressure && pressure < welcome, $"{infamous}, {pressure}, {welcome}");

        // Played, he wanted the greeting where they are held up, that line last, and nothing about snipers indoors (29 Dec 2026).
        Assert.Equal("Good evening.", run.Said[infamous - 1]);
        Assert.Equal("We have so much to show you.", run.Said[^1]);
        Assert.DoesNotContain(run.Said, line => line.Contains("sniper", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(run.Shown, line => line.Contains("OPERATION SHADOW SPARROW", StringComparison.Ordinal));
        Assert.Contains("SHADOW SPARROW", run.Shown);
    }

    [Theory]
    [InlineData("agent", "average", 24, 12)]
    [InlineData("secret", "good", 24, 10)]
    [InlineData("covert", "near-perfect", 32, 14)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new RetreatWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
