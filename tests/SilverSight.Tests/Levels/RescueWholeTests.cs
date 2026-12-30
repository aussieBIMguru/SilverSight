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

/// <summary>RESCUE in one life, from the table to the window. It sends only the commands a person would.</summary>
internal sealed class RescueWholeRun
{
    private const float Step = 1f / 60f;

    /// <summary>Seconds it watches the men for before it goes anyway.</summary>
    private const float MostPatience = 90f;

    internal static readonly Level Built = Bays.BuildRig(Rescue.Bay, RigTime.Day, -1, []);

    /// <summary>
    /// The way over the court nobody sees: what to wait for first, as anybody would who was watching the men, and then where to go, bent low.
    /// </summary>
    internal static readonly Leg[] Unseen =
    [
        new([(-28.5f, 10.4f)]),
        new([(-28.2f, 7f), (-28.2f, 2.4f)]) { When = run => !run.Faces("court.4", South) && !run.Faces("court.5", West) },
        new([(-28.2f, -6f), (-30.5f, -10.6f), (-30.5f, -14f), (-31.7f, -14f), (-31.7f, -13f)]) { When = run => (run.Gone("court.4") || run.Faces("court.4", North)) && !run.Faces("court.5", West) && run.Faces("court.1", East) && run.Of("court.1").X < -15f },
        new([(-30.5f, -12.8f), (-28.4f, -10f), (-28.4f, -7.4f), (-25.4f, -7.4f), (-25.2f, -11f), (-20f, -11f), (-16.2f, -11.2f), (-16.3f, -12.9f), (-18.4f, -12.9f), (-19.4f, -16.1f)])
        {
            When = run => run.Faces("court.1", East) && run.Of("court.1").X < -17f && !run.Faces("court.4", North),
        },
        new([(-18.4f, -13f), (-16.2f, -12.8f), (-15f, -11.1f), (-11.9f, -10.6f)]) { When = run => run.Faces("court.1", East) && run.Of("court.1").X is > -20.4f and < -12f },
        new([(-10f, -11.1f), (-9.4f, -8f), (-9.4f, -3f), (-7f, 4f), (-4f, 4f)]) { When = run => (run.Faces("court.3", South) && run.Of("court.3") is { X: > -10f, Y: > 0f }) || (run.Faces("court.3", West) && run.Of("court.3").X is > -12f and < -8.8f) },
    ];

    /// <summary>One go from one hiding place to the next: after so many seconds, or once something is so, or both.</summary>
    internal sealed record Leg((float X, float Z)[] Way)
    {
        public float Wait { get; init; }

        public Func<RescueWholeRun, bool>? When { get; init; }
    }

    private static readonly Vector2 North = -Vector2.UnitY, South = Vector2.UnitY, East = Vector2.UnitX, West = -Vector2.UnitX;

    /// <summary>Where a man is, in plan.</summary>
    private Vector2 Of(string id) => Body(id) is FigureState body ? new Vector2(body.Position.X, body.Position.Z) : default;

    /// <summary>Whether a man looks that way.</summary>
    private bool Faces(string id, Vector2 way) => Body(id) is FigureState body && Vector2.Dot(new Vector2(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw)), way) > 0.7f;

    /// <summary>Whether he isn't there at all on this clearance.</summary>
    private bool Gone(string id) => Body(id) is null;

    private FigureState? Body(string id) => Sim.Guards.All.FirstOrDefault(guard => guard.Id == id) is GuardState guard && Sim.Figures.States[guard.Figure] is { Absent: false } body ? body : null;

    private readonly LairFighter _bot;
    private readonly SimRandom _random;
    private readonly (float Error, float Between) _rifle;
    private readonly StringBuilder _log = new();
    private readonly Leg[] _court;
    private string _stage = "the table", _seenBy = string.Empty;
    private bool _sneaking = true;

    public RescueWholeRun(string clearance, string skill, uint seed, bool frozen = false, Leg[]? court = null)
    {
        Sim = Bays.NewSim(Built, Rescue.Bay, Difficulty.Find(clearance), seed: seed * 97u + 3u);
        _frozen = frozen;
        _court = court ?? Unseen;
        _random = new SimRandom(seed * 31u + 7u);
        _rifle = skill switch { "near-perfect" => (0.12f, 1.1f), "good" => (0.4f, 1.6f), _ => (0.7f, 2.2f) };
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed)
        {
            PullsTheTrigger = true, AfterStep = After, SidestepsWhenStuck = true, Gait = CommandButtons.Crouch,
            EngageMetres = skill == "near-perfect" ? 45f : skill == "good" ? 26f : 18f, FightsWhen = () => !_sneaking || (_seenBy.Length > 0 && !Sim.CellsOpen && Sim.Weapons.Current is not null),
        };
    }

    private readonly bool _frozen;

    public GameSim Sim { get; }

    /// <summary>Everything put on the screen, in order; the radio's lines are among them.</summary>
    public List<string> Shown { get; } = [];

    /// <summary>How near any of the men got to Eaglet on the walls, in metres.</summary>
    public float NearestToEaglet { get; private set; } = float.MaxValue;

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheTable() && TheCourt() && TheLock() && TheBox() && TheClimb() && TheWalls() && TheUpperRooms() ? "won"
            : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}{_log}";
    }

    /// <summary>Plays the first so many legs of the court. Null if nobody saw them; otherwise what happened.</summary>
    public string? PlayTheCourt(int legs)
    {
        if (!TheTable())
        {
            return "stuck at the table";
        }

        for (int i = 0; i < legs; i++)
        {
            if (!Cross(_court[i]) || _seenBy.Length > 0)
            {
                return $"leg {i}, begun with {Men}:{(_seenBy.Length > 0 ? _seenBy : $"stuck at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}")}";
            }
        }

        return null;
    }

    /// <summary>Seconds of the round the jailers walk in which a box pushed then gets over unseen, from when it can be pushed.</summary>
    public List<float> WhenTheBoxIsSafe(float seconds)
    {
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        _ = TheTable() && TheCourt() && TheLock() && Go(Escape.GantryY, (2.5f, 17f)) && _bot.Hold(20f, () => Sim.ScenePrompt.Text == push.Prompt);
        List<bool> seen = [];
        for (int i = 0; i < (seconds + push.Seconds) * 60f; i++)
        {
            Sim.Step(PlayerCommand.Idle, Step);
            After();
            seen.Add(Sim.WouldBeSeen(push));
        }

        int over = (int)(push.Seconds * 60f);
        return [.. Enumerable.Range(0, seen.Count - over).Where(i => !seen.Skip(i).Take(over + 1).Any(one => one)).Select(i => i / 60f)];
    }

    /// <summary>The nearest anybody came to noticing them before the box went over, 0 to 1.</summary>
    public float MostNotice { get; private set; }

    private string State() => $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, holding {Sim.Weapons.Current?.Definition.Id}, near by {StillUp()}";

    /// <summary>Which guards are on their feet within 25 m, where, and what each is about.</summary>
    private string StillUp() => string.Join(", ", Sim.Guards.All.Select(guard => (Guard: guard, Body: Sim.Figures.States[guard.Figure]))
        .Where(one => !one.Body.IsDown && !one.Body.Absent && Vector3.Distance(one.Body.Position, Sim.Player.Position) < 25f)
        .Select(one => $"{one.Guard.Id} {one.Guard.Mind} at {one.Body.Position.X:0.0},{one.Body.Position.Z:0.0}"));

    private void After()
    {
        Shown.AddRange(Sim.Messages);
        if (!Sim.CellsOpen)
        {
            foreach (GuardState guard in Sim.Guards.All)
            {
                MostNotice = MathF.Max(MostNotice, guard.Notice);
                if (guard.HasSpotted && _seenBy.Length == 0)
                {
                    Vector2 him = Of(guard.Id);
                    _seenBy = $"seen at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0} by {guard.Id} from {him.X:0.0},{him.Y:0.0}";
                }
            }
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

    private bool Go(float floor, params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 60f, floor));

    /// <summary>One leg. Where nobody is left to watch, or nobody moves, there is nothing to wait for.</summary>
    private bool Cross(Leg leg)
    {
        bool Watching() => !_frozen && leg.When is not null && !leg.When(this) && _seenBy.Length == 0;
        for (int i = 0; (i < leg.Wait * 60f || (i < MostPatience * 60f && Watching())) && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            After();
        }

        Men = string.Join("  ", Sim.Guards.All.Where(guard => guard.Id.StartsWith("court", StringComparison.Ordinal)).Select(guard => Sim.Figures.States[guard.Figure]).Select(body => $"{body.Position.X:0.0},{body.Position.Z:0.0},{body.Yaw * 180f / MathF.PI:0}"));
        return Go(Escape.CellY, leg.Way);
    }

    /// <summary>Where the men in the court were, and which way they faced, as the last leg was begun.</summary>
    public string Men { get; private set; } = string.Empty;

    /// <summary>The whole of what is said at it the first time; a press goes past it on any other.</summary>
    private bool TheTable() => _bot.Hold(60f, () => Sim.Seconds > 1.0 && !Sim.InScene);

    private bool TheCourt()
    {
        Next("the court");
        Sim.Guards.Frozen = _frozen;
        if (Sim.Weapons.SlotOf("halden_s") is >= 0 and int pistol)
        {
            // In the hand, in case: whoever is seen has a moment to stop him.
            Sim.Step(PlayerCommand.Idle with { SelectWeapon = pistol + 1 }, Step);
            After();
        }

        return _court.All(Cross) && _bot.Hold(1f, () => Done("bundle"));
    }

    private bool TheLock()
    {
        Next("the tower");
        Vector3 at = Built.Def.Devices.Single(one => one.Id == Rescue.Lock).Position;
        return Go(Escape.GantryY, (-1.2f, 15.9f)) && _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, 12f, () => Done("breakin"));
    }

    /// <summary>It waits as a person would: until both pairs of boots are going away, or are far enough off.</summary>
    private bool TheBox()
    {
        Next("the box");
        Sim.Guards.Frozen = false;
        PushDef push = Rescue.Scenes.Single(scene => scene.Id == Rescue.DropScene).Push!;
        if (!Go(Escape.GantryY, (2.5f, 17f)) || !_bot.Hold(20f, () => Sim.ScenePrompt.Text == push.Prompt))
        {
            return false;
        }

        // Boots that were on the way by and have gone past.
        bool before = false, gone = false;
        bool pushed = _bot.Hold(60f, () =>
        {
            bool sees = Sim.WouldBeSeen(push);
            gone |= before && !sees;
            before = sees;
            return gone;
        });
        _ = _bot.Hold(0.25f, () => false);
        Sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        After();
        return pushed && _bot.Hold(40f, () => Done("cells") && !Sim.InScene);
    }

    private bool TheClimb()
    {
        Next("the stair");
        _sneaking = false;
        return Go(Escape.GantryY, (32f, 16.4f)) && Go(Rescue.UpperY, (51.6f, 18f), (54.8f, 19f), (54.8f, 30.6f), (57.8f, 30.6f), (57.9f, 32f));
    }

    /// <summary>One man after another, the nearest to Eaglet first, and never through him.</summary>
    private bool TheWalls()
    {
        Next("the walls");
        int slot = Sim.Weapons.SlotOf("longacre_s");
        float wait = 1f;
        Vector2 off = Miss();
        for (int i = 0; i < 60 * 150 && !Done("walls") && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            PlayerCommand command = PlayerCommand.Idle with { Buttons = CommandButtons.Aim };
            wait -= Step;
            if (Sim.Weapons.CurrentIndex != slot)
            {
                command = i % 60 == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle;
            }
            else if (Sim.Weapons.Current is { Magazine: 0 } && i % 30 == 0)
            {
                command = PlayerCommand.Idle with { Buttons = CommandButtons.Reload };
            }
            else if (Target() is Vector3 at)
            {
                Vector3 to = at - Sim.ViewEye;
                float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) + off.X - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) + off.Y - Sim.Player.Pitch;
                bool fire = wait <= 0f && MathF.Abs(yaw) < 0.003f && MathF.Abs(pitch) < 0.003f && !EagletInTheWay();
                command = new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.06f, 0.06f), Math.Clamp(pitch, -0.06f, 0.06f), CommandButtons.Aim | (fire ? CommandButtons.Fire : CommandButtons.None));
                if (fire)
                {
                    (wait, off) = (_rifle.Between, Miss());
                }
            }

            Sim.Step(command, Step);
            After();
        }

        _log.Append($" | nearest to Eaglet {NearestToEaglet:0.0} m");
        return Done("walls");
    }

    private Vector2 Miss() => new Vector2(_random.NextFloat() - _random.NextFloat(), _random.NextFloat() - _random.NextFloat()) * _rifle.Error * MathF.PI / 180f;

    private Vector3? Target()
    {
        if (Sim.WallRunner is not (>= 0 and int runner))
        {
            return null;
        }

        Vector3 eaglet = Sim.Figures.States[runner].Position;
        (float Metres, Vector3? Chest) best = (float.MaxValue, null);
        foreach (string id in Escape.Marks)
        {
            FigureState body = Sim.Figures.States[LairRun.Figure(Built, id)];
            Vector3 chest = body.Position + Vector3.UnitY * 1.25f;
            float metres = Vector3.Distance(body.Position, eaglet);
            if (!body.IsDown && !body.Absent)
            {
                NearestToEaglet = MathF.Min(NearestToEaglet, metres);
                if (metres < best.Metres && Built.HasLineOfSight(Sim.State, Sim.ViewEye, chest, Sim.Player.Room))
                {
                    best = (metres, chest);
                }
            }
        }

        return best.Chest;
    }

    private bool EagletInTheWay()
    {
        Vector3 to = Sim.Figures.States[Sim.WallRunner].Position + Vector3.UnitY - Sim.ViewEye, aim = Sim.Aim.Direction(Sim.Player.Yaw, Sim.Player.Pitch);
        return (to - aim * Vector3.Dot(to, aim)).Length() < 1.3f;
    }

    private bool TheUpperRooms()
    {
        Next("the upper rooms");
        _sneaking = false;
        Sim.Guards.Frozen = _frozen;
        int pistol = Sim.Weapons.SlotOf("halden_s");
        Sim.Step(PlayerCommand.Idle with { SelectWeapon = pistol + 1 }, Step);
        After();
        const float y = Rescue.UpperY;
        if (!Fight((54.8f, 45f), (51f, 45f), (45f, 45f), (40.6f, 44f), (34f, 44f), (26f, 44f), (22.4f, 43.4f), (22.4f, 41.8f), (21f, 46f), (14.6f, 49f), (13.4f, 52.7f), (9.4f, 52.4f), (9.4f, 50f), (4.6f, 50f), (4.6f, 58f), (4.6f, 63.5f), (-4f, 63.4f)))
        {
            return false;
        }

        // Nobody who has seen them may be left: whoever is, is gone back for.
        Next("the witnesses");
        for (int tries = 0; tries < 12 && Sim.Witnesses > 0 && !Sim.PlayerDead; tries++)
        {
            GuardState? left = Sim.Guards.All.Where(guard => guard.HasSpotted && !Sim.Figures.States[guard.Figure].IsDown && !guard.Posed).MinBy(guard => Vector3.Distance(Sim.Figures.States[guard.Figure].Position, Sim.Player.Position));
            if (left is null)
            {
                break;
            }

            Vector3 at = Sim.Figures.States[left.Figure].Position;
            _ = _bot.GoTo(at.X, at.Z, 25f, at.Y);
        }

        return Go(y, (-12.4f, 63.5f), (-16f, 63.5f)) && _bot.Hold(30f, () => Sim.Mission.Outcome == MissionOutcome.Complete);
    }

    private bool Fight(params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            if (!Go(Rescue.UpperY, (x, z)))
            {
                return false;
            }

            // Only what is in sight, and back again: it walks in straight lines, and one behind a bookcase kept it there.
            foreach (LooseGun gun in Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There && MathF.Abs(gun.Position.Y - Rescue.UpperY) < 1.2f && Vector3.Distance(gun.Position, Sim.Player.Position) < 7f
                && Built.HasLineOfSight(Sim.State, Sim.ViewEye, gun.Position + Vector3.UnitY * 0.3f, Sim.Player.Room)).Take(2))
            {
                _ = _bot.GoTo(gun.Position.X, gun.Position.Z, 6f, Rescue.UpperY) && _bot.GoTo(x, z, 6f, Rescue.UpperY);
            }
        }

        return true;
    }
}

/// <summary>The whole of RESCUE, first the court alone, then with nobody shooting back, then with everybody.</summary>
public sealed class RescueWholeTests(ITestOutputHelper output)
{
    /// <summary>However many men there are about, there is a way over the court that nobody sees, for whoever watches them first. On the hardest there are five, and nothing in the hands.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheCourt_CanBeCrossedUnseen(string clearance)
    {
        string?[] seen = new string?[12];
        Parallel.For(0, seen.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => seen[i] = new RescueWholeRun(clearance, "near-perfect", (uint)i + 1u).PlayTheCourt(RescueWholeRun.Unseen.Length));
        string all = $"{clearance}: {seen.Count(one => one is null)} of {seen.Length}\n  {string.Join("\n  ", seen.Select(one => one ?? "unseen"))}";
        output.WriteLine(all);
        Assert.True(seen.Count(one => one is null) >= 9, all);
    }

    /// <summary>
    /// Every stretch of the court has more than one moment to go in: it tries each wait before each, and says which work and where the men were.
    /// For setting <see cref="RescueWholeRun.Unseen"/> again too, after a man is moved.
    /// </summary>
    [Fact]
    public void EveryStretchOfTheCourt_HasMomentsForIt()
    {
        RescueWholeRun.Leg[] way = [.. RescueWholeRun.Unseen];
        for (int leg = 0; leg < way.Length; leg++)
        {
            string?[] tried = new string?[16];
            string[] men = new string[16];
            float[] notice = new float[16];
            Parallel.For(0, tried.Length, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
            {
                RescueWholeRun.Leg[] one = [.. way];
                one[leg] = way[leg] with { Wait = i * 2f, When = null };
                RescueWholeRun run = new("covert", "near-perfect", 1u, court: one);
                (tried[i], notice[i], men[i]) = (run.PlayTheCourt(leg + 1), run.MostNotice, run.Men);
            });
            output.WriteLine($"leg {leg}:\n  {string.Join("\n  ", tried.Select((why, i) => $"{i * 2} s: men {men[i]}: {why ?? $"unseen, {notice[i]:0.00}"}"))}");
            int[] unseen = [.. Enumerable.Range(0, tried.Length).Where(i => tried[i] is null)];
            Assert.True(unseen.Length >= 3, $"leg {leg} has {unseen.Length} moments in half a minute");
            int best = unseen.MinBy(i => notice[i]);
            output.WriteLine($"leg {leg} takes {best * 2} s");
            way[leg] = way[leg] with { Wait = best * 2f, When = null };
        }
    }

    /// <summary>There is time enough to push the box and get it over, and it comes round again before anybody is tired of waiting.</summary>
    [Fact]
    public void TheBox_HasMomentsItIsSafeIn()
    {
        List<float> safe = new RescueWholeRun("covert", "near-perfect", 1u).WhenTheBoxIsSafe(40f);
        output.WriteLine($"{safe.Count / 60f:0.0} s of 40: {string.Join(", ", safe.Where((_, i) => i % 15 == 0).Select(at => $"{at:0.0}"))}");
        Assert.InRange(safe.Count / 60f, 6f, 30f);
        Assert.Contains(safe, at => at < 12f);
        Assert.Contains(safe, at => at > 25f);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        RescueWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);

        // Nothing there is to say goes unsaid, but for what somebody who runs through the upper rooms with nobody in the way is ahead of; and what
        // the scope finds waits for Sparrow to have said they can see.
        string[] outrun = [Rescue.Trophies, Rescue.Library, Rescue.WestGallery];
        int Heard(string line) => run.Shown.FindIndex(shown => shown.EndsWith(line, StringComparison.OrdinalIgnoreCase));
        int rank = Mission.RankOf(clearance);
        Assert.All(Rescue.TheCues.Where(cue => Mission.RankOf(cue.From) <= rank && !Escape.MarkLines.Contains(cue.Line) && !cue.Rooms.Any(outrun.Contains)), cue => Assert.True(Heard(cue.Line) >= 0, cue.Line));
        int first = run.Shown.FindIndex(shown => Escape.MarkLines.Any(line => shown.EndsWith(line, StringComparison.OrdinalIgnoreCase)));
        Assert.True(first > Heard("I can see you. Keep moving, and I'll clear the way."), $"{first}");
    }

    /// <summary>With everybody awake, on each clearance, by somebody who shoots as well as whoever plays it might.</summary>
    [Theory]
    [InlineData("agent", "average", 24, 14)]
    [InlineData("secret", "good", 24, 12)]
    [InlineData("covert", "near-perfect", 32, 10)]
    public void TheWholeWay_CanBeDoneInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new RescueWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
