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

/// <summary>AIRPORT in one life, from the road to the plane, with everything its clearance asks done on the way. It sends only the commands a person would.</summary>
internal sealed class AirportWholeRun
{
    private const float Step = 1f / 60f, Down = Airport.FieldY;

    internal static readonly Level Built = Bays.BuildRig(Airport.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly bool _secret, _vests;
    private readonly StringBuilder _log = new();
    private string _stage = "customs";

    public AirportWholeRun(string clearance, string skill, uint seed, bool frozen = false)
    {
        Sim = Bays.NewSim(Built, Airport.Bay, Difficulty.Find(clearance), seed: seed * 97u + 3u);
        Sim.Guards.Frozen = frozen;
        (_secret, _vests) = (clearance != "agent", clearance != "covert");
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed) { PullsTheTrigger = true, MindsBystanders = true, AfterStep = After, FightsWhen = () => Sim.RunnerLoose };
    }

    public GameSim Sim { get; }

    /// <summary>Whether it stops at the edge of the field to shoot back before it runs, and for how long at most.</summary>
    public bool FightsOnTheField { get; init; }

    private const float FieldFightSeconds = 6f;

    /// <summary>Everything said out loud, and everything put on the screen, in order.</summary>
    public List<string> Said { get; } = [];

    /// <inheritdoc cref="Said"/>
    public List<string> Shown { get; } = [];

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = Quietly() && TheChase() && ThePlane() ? "won" : Sim.PlayerDead ? $"died in {_stage}" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy} ({Hurt()})" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0},{Sim.Player.Position.Z:0}{_log}";
    }

    /// <summary>Everybody who is no guard and has been hurt, and where they are.</summary>
    private string Hurt() => string.Join(", ", Sim.People.All.Where(person => Sim.Figures.States[person.Figure] is { } body && (body.IsDown || body.Marks.Count > 0 || body.Health < Figures.FullHealth))
        .Select(person => $"{person.Def.Id} {person.State} {Sim.Figures.States[person.Figure].Position:0.0}"));

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, runner stop {Sim.RunnerStop}, wanted {Sim.WantedNow(0)}/{Sim.WantedNow(1)}/{Sim.WantedNow(2)}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}";

    /// <summary>Called after every step, for a test that watches.</summary>
    public Action? EachStep { get; set; }

    private void After()
    {
        EachStep?.Invoke();
        Said.AddRange(Sim.Guards.Spoken.Select(line => line.Text));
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

    private bool Go(params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 60f));

    private void Do(PlayerCommand command)
    {
        Sim.Step(command, Step);
        After();
    }

    /// <summary>Brings a slot to hand and waits for it.</summary>
    private bool Take(string id)
    {
        int slot = Sim.Weapons.SlotOf(id);
        for (int i = 0; i < 180 && slot >= 0; i++)
        {
            if (Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready)
            {
                return true;
            }

            Do(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle);
        }

        return false;
    }

    /// <summary>Looks at a place that may be moving, and holds the trigger until a thing is so.</summary>
    private bool ScanUntil(Func<Vector3> at, Func<bool> until, float seconds = 8f)
    {
        for (int i = 0; i < seconds * 60f && !until() && !Sim.PlayerDead; i++)
        {
            LookAt(at(), CommandButtons.Fire);
        }

        return until();
    }

    /// <summary>One step of turning to a place, with a button held once it is looked at.</summary>
    private void LookAt(Vector3 at, CommandButtons then)
    {
        Vector3 to = Vector3.Normalize(at - Sim.ViewEye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Asin(to.Y) - Sim.Player.Pitch;
        bool on = MathF.Abs(yaw) < 0.05f && MathF.Abs(pitch) < 0.05f;
        Do(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), on ? then : CommandButtons.None));
    }

    private bool Courier(int which)
    {
        // The last of them is not there at all to begin with.
        _bot.Hold(20f, () => Sim.WantedFigure(which) >= 0);
        int figure = Sim.WantedFigure(which);
        return figure >= 0 && AirportFinder.StandBefore(Sim, figure, Sim.Player.Position, Sim.Player.Room) is Vector3 at && Go((at.X, at.Z)) && ScanUntil(() => Sim.Figures.States[figure].Position + Vector3.UnitY * 1.58f, () => Sim.IsTagged(Airport.Couriers[which]));
    }

    private bool Bag(int which)
    {
        if (!_secret)
        {
            return true;
        }

        int prop = Sim.WantedBag(Airport.Bags[which]);
        PropDef bag = Built.Props[prop].Def;
        return AirportFinder.StandByBag(Sim, prop, Sim.Player.Position, Sim.Player.Room) is Vector3 at && Go((at.X, at.Z)) && Take("scanner")
            && ScanUntil(() => ((bag.Min + bag.Max) / 2f) with { Y = bag.Max.Y }, () => Sim.IsTagged(Airport.Bags[which])) && Take(Sim.Weapons.Slots[0].Definition.Id);
    }

    /// <summary>Plays it as far as the last of them breaking loose.</summary>
    public bool Arrests() => Quietly();

    /// <summary>Seconds it stands about in the second hall before it looks for anybody: a bot knows who they are and is done in half a minute, and a person is not.</summary>
    public float LooksRoundSeconds { get; init; }

    private bool LooksRound()
    {
        if (LooksRoundSeconds > 0f && !Go((78f, 32f)))
        {
            return false;
        }

        _bot.Hold(LooksRoundSeconds, () => false);
        return true;
    }

    private bool Quietly()
    {
        if (!Go((15f, 41f), (15f, 37f), (15f, 26f), (25f, 24.6f), (33f, 25.4f), (37.2f, 26.5f)))
        {
            return false;
        }

        // Into the tray while the count says it is blind, and through the arch after it.
        for (int i = 0; i < 60 * 60 && Sim.Screening != ScreeningStage.OnBelt; i++)
        {
            LookAt(Airport.TrayAt, Sim.ScannerCount is (true, > 2f) && Sim.TrayPrompt.Text.Length > 0 ? CommandButtons.Use : CommandButtons.None);
        }

        if (Sim.Screening != ScreeningStage.OnBelt || !Go((38.6f, 25.4f), (41.8f, 25.4f), (44.8f, 26.5f)))
        {
            return false;
        }

        for (int i = 0; i < 60 * 12 && Sim.Screening != ScreeningStage.Through; i++)
        {
            LookAt(Airport.TrayEnd, i % 10 == 0 && Sim.Screening == ScreeningStage.Out ? CommandButtons.Use : CommandButtons.None);
        }

        _bot.Hold(2f, () => false);
        Next("departures");
        if (!Take("scanner") || !Go((48.6f, 26f), (52.4f, 26f), (66f, 32f)) || !LooksRound() || !Courier(1) || !Courier(0) || !Courier(2))
        {
            return false;
        }

        // By the staff door, which he is going to run for: a person who had been told to stay near him.
        if (!Go((94f, 41f)))
        {
            return false;
        }

        Next("the arrests");
        _bot.Hold(100f, () => Sim.RunnerStop >= 0);
        return Sim.RunnerLoose;
    }

    private bool TheChase()
    {
        Next("behind the staff door");
        if (!Take("suitcase"))
        {
            return false;
        }

        Do(PlayerCommand.Idle with { Buttons = CommandButtons.Special });
        _bot.Hold(1.5f, () => false);
        if (!Go((94f, 41f), (94f, 47f), (97f, 48f), (102f, 48f), (102f, 52.4f), (103.2f, 55f), (107f, 57.6f), (112.6f, 57f), (117.4f, 55f), (117.4f, 53f)))
        {
            return false;
        }

        if (!Go((123f, 52.4f), (123f, 48f), (129f, 48f)))
        {
            return false;
        }

        Next("baggage");
        if (!Go((137.6f, 48f), (146f, 48f), (152f, 44.4f)) || !Bag(0) || !Go((151.4f, 48f)))
        {
            return false;
        }

        if (_secret && (!Go((151.2f, 57.6f), (149.5f, 65f), (149.5f, 68f), (146f, 71.6f)) || !Bag(1) || !Go((149.5f, 68f), (149.5f, 64f), (151.2f, 57f), (151.2f, 49f))))
        {
            return false;
        }

        if (!Go((155f, 46.8f), (158f, 48.6f), (166f, 49f), (175f, 50f)) || (_secret && !(Go((176.6f, 51.6f)) && Bag(2))) || !Go((181.6f, 50f)))
        {
            return false;
        }

        // The door is barred, and there is a room with a vest in it on the way back: a person has a look.
        if (Sim.RunnerHoldsADoor && _vests && !Go((181f, 44.6f), (180.4f, 38.6f), (170f, 38.6f), (170f, 33.4f), (173.6f, 33.2f), (170f, 33.4f), (170f, 38.6f), (180.4f, 38.6f), (181f, 44.6f), (181.6f, 50f)))
        {
            return false;
        }

        if (!Go((182.2f, 47f), (181.6f, 50f)))
        {
            return false;
        }

        _bot.Hold(Airport.BayDoorSeconds + 4f, () => !Sim.RunnerHoldsADoor);
        Next("the loading bay");
        return Go((186.6f, 50f), (194f, 50f), (202f, 50f));
    }

    private bool ThePlane()
    {
        Next("the field");
        WalkerBot legs = new(Sim);
        if (!legs.WalkTo(207f, 50f, seconds: 10f))
        {
            return false;
        }

        if (FightsOnTheField)
        {
            int[] last = [.. Enumerable.Range(0, Built.Figures.Count).Where(figure => Built.Figures[figure].Def.Id.StartsWith("apron.", StringComparison.Ordinal))];
            _bot.Hold(FieldFightSeconds, () => last.All(figure => Sim.Figures.States[figure] is { IsDown: true } or { Absent: true }));
        }

        // Out on the field it does what a person would, and runs.
        for (int i = 0; i < 60 * 90 && !Sim.Boarded && !Sim.PlaneMissed && !Sim.PlayerDead; i++)
        {
            Vector3 foot = Sim.RampFootNow;
            Vector2 to = new Vector2(foot.X, foot.Z) - new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z);
            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - Sim.Player.Yaw, MathF.Tau);
            Do(new PlayerCommand(new Vector2(0f, 1f), Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None));
        }

        for (int i = 0; i < 60 * 25 && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Do(PlayerCommand.Idle);
        }

        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }
}

/// <summary>The whole of AIRPORT, first with nobody shooting back and then with everybody.</summary>
public sealed class AirportWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        AirportWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Said) + "\n--\n" + string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
        Assert.Equal(0, run.Sim.Mission.Stats.CiviliansHarmed);

        // What Gavin asked to be said, word for word where he gave the words.
        foreach (string line in (string[])["Sir, can you come with us please...", "I guess...", "We're going to need to check your bags out the back, madam.", "If you insist..."])
        {
            Assert.Contains(line, run.Said);
        }

        Assert.Contains(run.Said, line => line.Contains("pleasant flight", StringComparison.Ordinal));
        Assert.Contains(run.Shown, line => line.Contains("BOARD THAT PLANE", StringComparison.Ordinal));
    }

    /// <summary>When he shoots, the passengers run for the entrance (Gavin's own words), and nobody goes through the staff door after him: three in twenty-four were shot by mistake in the canteen when they did.</summary>
    [Fact]
    public void TheCrowdRunsForTheEntrance_AndNotTheWayHeWent()
    {
        AirportWholeRun run = new("agent", "near-perfect", 3u, frozen: true);
        Assert.True(run.Arrests());
        GameSim sim = run.Sim;
        string[] behind = [Airport.Lobby, Airport.BackWest, Airport.BackEast, Airport.Canteen, Airport.LostProperty];
        Person[] upstairs = [.. sim.People.All.Where(person => sim.Level.Def.Rooms.Single(room => room.Id == person.Def.Room).FloorY == 0f && !person.Def.Steady && sim.Figures.States[person.Figure] is { Absent: false, IsDown: false } && person.Figure != sim.Runner)];
        Assert.True(upstairs.Length > 30, $"only {upstairs.Length} about");
        float clear = 0f;
        for (int i = 0; i < 60 * 60 && clear == 0f; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            foreach (Person person in upstairs)
            {
                Assert.False(sim.Figures.States[person.Figure] is { Absent: false } body && behind.Contains(sim.Level.Rooms[body.Room].Def.Id), $"{person.Def.Id} ran after him");
            }

            clear = upstairs.Count(person => !sim.Figures.States[person.Figure].Absent && !person.Fleeing) == 0 || upstairs.All(person => sim.Figures.States[person.Figure].Absent) ? i / 60f : 0f;
        }

        string left = string.Join("; ", upstairs.Where(person => !sim.Figures.States[person.Figure].Absent).Select(person => $"{person.Def.Id} {person.State} {sim.Figures.States[person.Figure].Position:0}"));
        output.WriteLine($"{upstairs.Length} people; everybody running or gone after {clear:0.0} s; still in it then: {left}");
        for (int i = 0; i < 60 * 45; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        string after = string.Join("; ", upstairs.Where(person => !sim.Figures.States[person.Figure].Absent).Select(person => $"{person.Def.Id} {person.State} {sim.Figures.States[person.Figure].Position:0}"));
        output.WriteLine($"45 s later: {after}");
        Assert.True(upstairs.Count(person => !sim.Figures.States[person.Figure].Absent) <= upstairs.Length / 10, "still in it: " + after);
    }

    [Theory]
    [InlineData("agent", "average", 24, 12)]
    [InlineData("secret", "good", 24, 10)]
    [InlineData("covert", "near-perfect", 12, 6)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new AirportWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
