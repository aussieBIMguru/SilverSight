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
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Levels;

/// <summary>PLANE in one life, from the ramp to the flight deck, with everything its clearance asks done on the way. It sends only the commands a person would.</summary>
internal sealed class PlaneWholeRun
{
    private const float Step = 1f / 60f, Up = Plane.UpperY;

    internal static readonly Level Built = Bays.BuildRig(Plane.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly bool _sneaks, _files;
    private readonly StringBuilder _log = new();
    private string _stage = "the hold";

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="frozen">Whether everybody else stands still.</param>
    public PlaneWholeRun(string clearance, string skill, uint seed, bool frozen = false)
    {
        Sim = Bays.NewSim(Built, Plane.Bay, Difficulty.Find(clearance), seed: seed * 89u + 5u);
        Sim.Guards.Frozen = frozen;
        (_sneaks, _files) = (clearance != "agent" && !frozen, clearance == "covert");
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed) 
        {
            // In a room full of seats nobody shoots it out from one end to the other: it closes to a few rows.
            PullsTheTrigger = true, AfterStep = After, EngageMetres = skill == "near-perfect" ? 45f : 12f,
        };
    }

    public GameSim Sim { get; }

    /// <summary>Everything said out loud, and everything put on the screen, in order.</summary>
    public List<string> Said { get; } = [];

    /// <inheritdoc cref="Said"/>
    public List<string> Shown { get; } = [];

    /// <summary>Whether it was never seen in the hold.</summary>
    public bool Unseen { get; private set; } = true;

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheHold() && TheStair() && TheCabin() && TheBays() && TheDeck() ? "won" : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end}{(Unseen ? " unseen" : string.Empty)} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}{_log}";
    }

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}";

    private void After()
    {
        Unseen &= Sim.Player.Position.Y > 1f || !Sim.Guards.All.Any(guard => guard.HasSpotted);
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

    /// <summary>Whether anybody near enough to matter is looking the player's way, with nothing between.</summary>
    private bool Faced() => Sim.Guards.All.Any(guard =>
    {
        FigureState body = Sim.Figures.States[guard.Figure];
        Vector3 to = Sim.Player.Position - body.Position;
        return !body.Absent && !body.IsDown && to.Length() < 26f
            && MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau)) < 80f * MathF.PI / 180f
            && Sim.Level.HasLineOfSight(Sim.State, body.Position + Vector3.UnitY * 1.62f, Sim.Player.Eye, body.Room);
    });

    private bool Go(params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 60f));

    /// <summary>The same up in the cabin.</summary>
    private bool GoUp(params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 90f, Up));

    /// <summary>Below, on a clearance that asks to be unseen: it waits for a back to be turned before each leg.</summary>
    private bool Creep(params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            if (Sim.Weapons.Slots[0] is { Magazine: 0, Reserve: 0 } && Sim.Weapons.CurrentIndex == 0)
            {
                Arm();
            }

            if (_sneaks)
            {
                _bot.Hold(25f, () => !Faced());
            }

            if (!Go((x, z)))
            {
                return false;
            }
        }

        return true;
    }

    private bool Use(string device, float seconds = 25f, Func<bool>? until = null)
    {
        int index = Built.Def.Devices.ToList().FindIndex(one => one.Id == device);
        Vector3 at = Built.Def.Devices[index].Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, seconds, until ?? (() => Sim.Devices.Status[index].Opened));
    }

    /// <summary>Brings a slot to hand and waits for it.</summary>
    private void Take(string id)
    {
        int slot = Sim.Weapons.SlotOf(id);
        for (int i = 0; i < 180 && slot >= 0 && !(Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            Sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
            After();
        }
    }

    /// <summary>The best gun it has: one of theirs if it has one, and what is in the suitcase if not.</summary>
    private void Arm()
    {
        if (Sim.Weapons.SlotOf("krieg") >= 0)
        {
            Take("krieg");
            return;
        }

        Take("suitcase");
        if (Sim.Weapons.Current is { Definition.Id: "suitcase" })
        {
            Sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
            _bot.Hold(1.5f, () => false);
        }
    }

    private bool TheHold()
    {
        // Nobody asks an Agent to be quiet.
        if (Sim.Difficulty.Name == Difficulty.Find("agent").Name && !Sim.Guards.Frozen)
        {
            Arm();
        }

        // The silencer on, and the quiet way about it.
        else Sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
        _bot.Hold(3f, () => false);
        return Creep((8.4f, 0f), (10.2f, 0.2f), (15f, 0.2f), (20.6f, 2.4f), (23.2f, 3.1f), (26.7f, 3.4f)) && Use(Plane.Boxes[0])
            && Creep((28.4f, 3.1f), (30.4f, 2.4f), (35f, -2.3f), (37.3f, -2.5f)) && Use(Plane.CaseSpot, 25f, () => Sim.Mission.StateOf("canister") == ObjectiveState.Done)
            && Creep((43.4f, -2.4f), (46.7f, -3.4f)) && Use(Plane.Boxes[1])
            && Creep((42.6f, -2.7f), (40.3f, -2.4f), (40.3f, 0f), (42.8f, 1.6f), (47.4f, 0.4f), (50f, -0.4f), (55f, -2.6f)) && Use(Plane.Boxes[2]);
    }

    private bool TheStair()
    {
        Next("the stair");
        if (!Creep((50f, -0.4f), (47.6f, 1f), (48.2f, 3.2f)))
        {
            return false;
        }

        Arm();
        return GoUp((55.2f, 3.2f), (55f, 0f), (57.4f, -1.2f)) && Sim.Mission.StateOf("up") == ObjectiveState.Done;
    }

    private bool TheCabin()
    {
        if (!_files)
        {
            return true;
        }

        Next("the cabin");
        if (!GoUp((55f, -3f), (52f, -3.4f), (47f, -3.7f), (42.4f, -3.7f), (42.4f, -1.9f), (38.9f, -2f), (37.8f, -1f), (37.9f, 0f)))
        {
            return false;
        }

        int computer = Built.Def.Devices.ToList().FindIndex(one => one.Id == Plane.Computer);
        if (!Use(Plane.Computer, 10f, () => Sim.Devices.Status[computer].Planted) || !_bot.Hold(Plane.CopySeconds + 5f, () => Sim.Devices.Status[computer].Ready) || !GoUp((37.9f, 0f)) || !Use(Plane.Computer, 10f, () => Sim.Mission.StateOf("files") == ObjectiveState.Done))
        {
            return false;
        }

        return GoUp((38.9f, -2f), (42.4f, -1.9f), (42.4f, -3.7f), (52f, -3.4f), (55f, -3f));
    }

    private bool TheBays()
    {
        Next("bay one");
        Arm();
        if (!GoUp((60.6f, -2.1f), (62.9f, -2.1f), (66.4f, -2.1f), (70.8f, -2.1f), (75f, -2.1f), (79f, -2.1f)))
        {
            return false;
        }

        Next("bay two");
        Arm();
        if (!GoUp((82.6f, -2.1f), (82.6f, 0f), (82.6f, -2.1f), (86f, -2.1f), (90.6f, -2.1f), (96f, -2.1f), (101f, -2.1f), (103f, -2.1f), (103f, 1.3f), (104.4f, 1.3f)))
        {
            return false;
        }

        Next("the side door");
        return Use(Plane.DoorPanel) && _bot.Hold(15f, () => Sim.Blowout == BlowoutStage.Over);
    }

    private bool TheDeck()
    {
        Next("the deck");
        if (!GoUp((106f, 2.1f), (109f, 2.1f), (117f, 2.1f), (125f, 2.1f), (125.4f, 0f), (128.6f, 0f)))
        {
            return false;
        }

        // Seen in the hold, the mission has failed as any does, and the door says so. It is a fight won all the same: whether the hold can
        // be crossed unseen is asked by itself.
        if (Sim.Mission.StateOf("unseen") == ObjectiveState.Failed)
        {
            _bot.GoTo(129.7f, 0f, 3f, Up);
            return Sim.Mission.Objectives.All(objective => objective.Id is "unseen" or "deck" || Sim.Mission.StateOf(objective.Id) == ObjectiveState.Done) && Shown.Contains("THE MISSION HAS FAILED");
        }

        if (!GoUp((131.8f, 0f)))
        {
            return false;
        }

        for (int i = 0; i < 60 * 40 && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Sim.Step(PlayerCommand.Idle, Step);
            After();
        }

        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    private FigureState Who(string id) => Sim.Figures.States[Enumerable.Range(0, Built.Figures.Count).Single(i => Built.Figures[i].Def.Id == id)];

    /// <summary>
    /// The hold alone, by somebody who knows the rounds (<see cref="UnseenWalker"/>), up to the cabin. Shoots only the two at the end who stand at what
    /// is wanted, from behind and with the silencer on. Says "unseen", or what went wrong.
    /// </summary>
    /// <param name="clearance">The clearance.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="waits">Seconds it stands on the ramp first, so that no two runs find the men in the same place.</param>
    public static string Sneak(string clearance, uint seed, float waits)
    {
        UnseenWalker walker = new(() => Bays.NewSim(Built, Plane.Bay, Difficulty.Find(clearance), seed: seed * 89u + 5u), 0f, new Vector2(0.6f, -4.2f), new Vector2(55.8f, 4.2f));
        GameSim sim = walker.Sim;
        FigureState Who(string id) => sim.Figures.States[Enumerable.Range(0, Built.Figures.Count).Single(i => Built.Figures[i].Def.Id == id)];

        bool Use(string id, Func<bool>? until = null)
        {
            int index = Built.Def.Devices.ToList().FindIndex(one => one.Id == id);
            return walker.At(() => Built.Def.Devices[index].Position, CommandButtons.Use, 8f, until ?? (() => sim.Devices.Status[index].Opened));
        }

        bool PutDown(string id) => walker.At(() => Who(id).Position + Vector3.UnitY * 1.62f, CommandButtons.Fire, 3f, () => Who(id).IsDown);

        walker.Tick(PlayerCommand.Idle with { Buttons = CommandButtons.Special | CommandButtons.Crouch });
        walker.Wait(3f + waits);
        bool there = walker.GoTo(26.7f, 3.4f, 4f) && Use(Plane.Boxes[0])
            && walker.GoTo(37.3f, -2.4f, 4f) && Use(Plane.CaseSpot, () => sim.Mission.StateOf("canister") == ObjectiveState.Done)
            && walker.GoTo(46.7f, -3.4f, 4f) && Use(Plane.Boxes[1])
            && walker.GoTo(45.6f, 2.2f, 1f) && PutDown("foot.1")
            && (clearance != "covert" || (walker.GoTo(50.4f, -2.6f, 1f) && PutDown("avionics.1")))
            && walker.GoTo(55f, -2.6f, 4f) && Use(Plane.Boxes[2])
            && walker.GoTo(48.2f, 3.2f, 3f);

        // Up the stair on their feet.
        for (int i = 0; there && !walker.Seen && i < 60 * 8 && sim.Mission.StateOf("up") != ObjectiveState.Done; i++)
        {
            float off = MathF.IEEERemainder(-MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
            walker.Tick(new PlayerCommand(MathF.Abs(off) < 0.3f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.Walk | (i % 30 == 0 ? CommandButtons.Use : CommandButtons.None)));
        }

        string where = $"at {sim.Player.Position.X:0},{sim.Player.Position.Z:0}";
        return sim.Mission.StateOf("unseen") == ObjectiveState.Done && sim.Mission.StateOf("up") == ObjectiveState.Done ? "unseen"
            : sim.Mission.StateOf("unseen") == ObjectiveState.Failed || walker.Seen ? $"seen by {string.Join("+", sim.Guards.All.Where(guard => guard.HasSpotted).Select(guard => $"{Built.Figures[guard.Figure].Def.Id} from {sim.Figures.States[guard.Figure].Position.X:0},{sim.Figures.States[guard.Figure].Position.Z:0}"))} {where}; {walker.FirstNoticed}"
            : walker.Trouble.Length > 0 ? walker.Trouble : $"stuck {where}";
    }
}

/// <summary>The whole of PLANE, first with nobody shooting back and then with everybody; and the hold by itself, unseen.</summary>
public sealed class PlaneWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        PlaneWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Said) + "\n--\n" + string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
        Assert.Equal(MissionOutcome.Complete, run.Sim.Mission.Outcome);

        // Gavin's own words, at the end.
        Assert.Contains(run.Said, line => line.StartsWith("Hands where I can see them", StringComparison.Ordinal));
        Assert.Contains(run.Said, line => line.Contains("the beauty of autopilot", StringComparison.Ordinal));
        Assert.Contains(run.Said, line => line.Contains("the agency will never find you, little bird", StringComparison.Ordinal));
        Assert.Contains("MISSING IN ACTION", run.Shown);
    }

    /// <summary>
    /// Gavin: "we also need to stealth our way through the cargo hold undetected, should be possible". Somebody who has watched the rounds, goes
    /// crouched, and shoots nobody but the two at the end who stand at what is wanted, with the silencer on. All of the hold, in one go.
    /// </summary>
    [Theory]
    [InlineData("secret", 6)]
    [InlineData("covert", 6)]
    public void TheHold_CanBeCrossedUnseen(string clearance, int atLeast)
    {
        const int tries = 8;
        string[] ends = new string[tries];
        Parallel.For(0, tries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = PlaneWholeRun.Sneak(clearance, (uint)n + 1u, n * 2.3f));
        int unseen = ends.Count(end => end == "unseen");
        string all = $"{clearance}: unseen {unseen} of {tries}; " + string.Join(", ", ends.GroupBy(end => end).OrderByDescending(group => group.Count()).Select(group => $"{group.Key} x{group.Count()}"));
        output.WriteLine(all);
        Assert.True(unseen >= atLeast, all);
    }

    [Theory]
    [InlineData("agent", "average", 24, 12)]
    [InlineData("secret", "good", 24, 10)]
    [InlineData("covert", "near-perfect", 32, 14)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new PlaneWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
