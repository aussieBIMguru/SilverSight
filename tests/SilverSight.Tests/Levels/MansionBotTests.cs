using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>MANSION played by bots, a stretch at a time (R49): the rifles from the rise, and each stretch after them quietly and loudly.</summary>
public sealed class MansionBotTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f, WaitSeconds = 40f;

    private static readonly Level Built = Bays.BuildRig(Mansion.Bay, RigTime.Day, -1, []);

    /// <summary>The same with nobody at the rifles: for whoever has dealt with them, and without the stir that dealing with them here and now would make.</summary>
    private static readonly Level NoRifles = WithoutRifles();

    private static Level WithoutRifles(string? onlyHim = null)
    {
        // With one named, he is the only man there: anybody else's torch would light the player for him.
        LevelDef def = Built.Def;
        return Level.Build(def with { Figures = [.. def.Figures.Where(figure => onlyHim is null ? figure.Guard?.Nest is null : figure.Guard is null || figure.Id == onlyHim)] });
    }

    private sealed record Stretch(Vector3 Start, (float X, float Z, float Y)[] Way, string[] Done);

    private static Stretch Find(string name) => name switch
    {
        "the gardens" => new(new Vector3(22f, 0f, 78f),
            [(10f, 76.5f, 0f), (0f, 72f, 0f), (-4f, 63f, 0f), (-4f, 59.5f, -Mansion.CanalDeep), (-4f, 55f, 0f), (-8f, 47f, 0f), (0f, 38f, 0f), (5.9f, 36f, 0f)], []),
        "the attic and upstairs" => new(new Vector3(6.5f, Mansion.AtticY, 30.6f),
            [(8f, 23f, Mansion.AtticY), (25f, 14f, Mansion.AtticY), (26f, 9f, Mansion.AtticY), (21.4f, 1.2f, Mansion.AtticY), (13.5f, 2f, Mansion.UpperY), (13.5f, 3.6f, Mansion.UpperY), (13.5f, 6f, Mansion.UpperY), (19.8f, 5.4f, Mansion.UpperY), (24f, 5.4f, Mansion.UpperY), (30f, 6.4f, Mansion.UpperY), (30f, 10f, Mansion.UpperY), (34f, 10f, Mansion.UpperY), (41.9f, 4f, Mansion.UpperY)], []),
        "down to the study" => new(new Vector3(34f, Mansion.UpperY, 10f),
            [(30f, 10f, Mansion.UpperY), (30f, 24f, Mansion.UpperY), (22f, 23.6f, Mansion.UpperY), (22f, 14f, 0f), (17f, 6.2f, 0f), (14f, 10f, 0f), (10f, 10f, 0f), (2f, 8.6f, 0f)], ["alarms"]),
        _ => new(new Vector3(-2f, 0f, 5.5f),
            [(-1.9f, 14.5f, Mansion.BaseY), (1.6f, 14.2f, Mansion.BaseY), (8.6f, 14.2f, Mansion.BaseY), (11f, 14.2f, Mansion.BaseY), (12.9f, 18f, Mansion.BaseY), (15.5f, 18f, Mansion.BaseY), (19f, 18.5f, Mansion.BaseY), (19f, 21.8f, Mansion.BaseY), (23.6f, 22f, Mansion.BaseY), (24f, 24.6f, Mansion.BaseY), (35.6f, 25.4f, Mansion.BaseY), (36f, 27.5f, Mansion.BaseY)], ["alarms"]),
    };

    private static GameSim Begin(Difficulty difficulty, Stretch stretch, uint seed, Level? level = null)
    {
        GameSim sim = Bays.NewSim(level ?? NoRifles, Mansion.Bay, difficulty, seed: seed);
        Idle(sim, 0.5f, CommandButtons.None);

        // Whoever is past the security room has dealt with the alarms.
        if (stretch.Done.Contains("alarms"))
        {
            bool frozen = sim.Guards.Frozen;
            sim.Guards.Frozen = true;
            sim.Devices.Paused = true;
            Vector3 feet = new(41.9f, Mansion.UpperY, 4f);
            sim.Player.Place(sim.Level, feet, -MathF.PI / 2f);
            for (int i = 0; i < 600 && sim.Mission.StateOf("alarms") != ObjectiveState.Done; i++)
            {
                Vector3 to = new Vector3(43.08f, Mansion.UpperY + 1.3f, 4f) - sim.ViewEye;
                float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - sim.Player.Pitch;
                sim.Step(new PlayerCommand(Vector2.Zero, 0f, pitch, i > 5 ? CommandButtons.Use : CommandButtons.None), Step);
            }

            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("alarms"));
            sim.Guards.Frozen = frozen;
            sim.Devices.Paused = false;
        }

        sim.Player.Place(sim.Level, stretch.Start, 0f);
        Assert.True(sim.Player.Room >= 0);
        return sim;
    }

    private static void Idle(GameSim sim, float seconds, CommandButtons hold)
    {
        for (float t = 0f; t < seconds; t += Step)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    private static bool Faced(GameSim sim) => sim.Guards.All.Any(guard =>
    {
        FigureState body = sim.Figures.States[guard.Figure];
        Vector3 to = sim.Player.Position - body.Position;
        return !body.Absent && !body.IsDown && to.Length() < 26f
            && MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau)) < 80f * MathF.PI / 180f
            && sim.Level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.62f, sim.Player.Eye, body.Room);
    });

    private static string Where(GameSim sim) => $"at {sim.Player.Position:0.0} in {(sim.Player.Room < 0 ? "nowhere" : sim.Level.Rooms[sim.Player.Room].Def.Id)}";

    private static string NoticedBy(GameSim sim) => string.Join(" and ", sim.Guards.All.Where(guard => guard.HasSpotted && !sim.Figures.States[guard.Figure].IsDown).Take(2).Select(guard => sim.Level.Figures[guard.Figure].Def.Id));

    /// <summary>Crouched and silenced; half the time it shoots whoever it sees, and half it leaves everybody be. It waits for a back to turn.</summary>
    [Theory]
    [InlineData("the gardens", "agent", 12, 2)]
    [InlineData("the attic and upstairs", "agent", 12, 2)]
    [InlineData("down to the study", "agent", 12, 2)]
    [InlineData("underneath", "agent", 12, 2)]
    [InlineData("the gardens", "secret", 12, 2)]
    [InlineData("the attic and upstairs", "secret", 12, 2)]
    [InlineData("down to the study", "secret", 12, 2)]
    [InlineData("underneath", "secret", 12, 2)]
    [InlineData("the gardens", "covert", 24, 4)]
    [InlineData("the attic and upstairs", "covert", 24, 4)]
    [InlineData("down to the study", "covert", 24, 4)]
    [InlineData("underneath", "covert", 24, 4)]
    public void EveryStretch_CanBeDoneUnnoticed(string name, string clearance, int tries, int atLeast)
    {
        Stretch stretch = Find(name);
        string[] ends = new string[tries];
        Parallel.For(0, tries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Begin(Difficulty.Find(clearance), stretch, (uint)(n + 1) * 17u);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
            Idle(sim, 2.5f + n % 20, CommandButtons.Crouch);
            bool Noticed() => sim.Guards.AlarmOn || sim.Guards.All.Any(guard => guard.HasSpotted && !sim.Figures.States[guard.Figure].IsDown);
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n + 1u, 1)
            {
                PullsTheTrigger = true, FightsWhen = n % 2 == 0 ? null : static () => false, Always = CommandButtons.Crouch, Stop = Noticed,
            };
            ends[n] = "through";
            foreach ((float x, float z, float y) in stretch.Way)
            {
                for (float t = 0f; t < WaitSeconds && Faced(sim) && !Noticed(); t += Step)
                {
                    Idle(sim, Step / 2f, CommandButtons.Crouch);
                }

                if (!bot.GoTo(x, z, floorY: y))
                {
                    ends[n] = $"({x}, {z}) {(sim.PlayerDead ? "dead" : Noticed() ? $"alarm {sim.Guards.AlarmOn}, noticed by {NoticedBy(sim)}" : "stuck")} {Where(sim)}";
                    break;
                }
            }
        });

        output.WriteLine($"{name}, {clearance}:\n{string.Join("\n", ends.GroupBy(end => end).OrderByDescending(group => group.Count()).Select(group => $"  {group.Count()} {group.Key}"))}");
        int through = ends.Count(end => end == "through");
        Assert.True(through >= atLeast, $"{name} on {clearance} was crossed unnoticed {through} times in {tries}; {atLeast} were asked.");
    }

    /// <summary>A marksman left alive watches the gardens, and only finds whoever is lit or right under him: they can be crossed crouched and in the dark.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void OneRifleLeftAlive_DoesNotShutTheGardens(string clearance)
    {
        Stretch stretch = Find("the gardens");
        string[] rifles = [.. Mansion.Snipers.Take(clearance == "agent" ? 4 : clearance == "secret" ? 5 : 6)];
        string[] ends = new string[rifles.Length];
        Parallel.For(0, rifles.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Begin(Difficulty.Find(clearance), stretch, (uint)n + 5u, WithoutRifles(rifles[n]));
            sim.Guards.Frozen = false;
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n + 1u, 1) { FightsWhen = static () => false, Always = CommandButtons.Crouch };
            bool through = stretch.Way.All(place => bot.GoTo(place.X, place.Z, floorY: place.Y));
            ends[n] = $"{(through ? "THROUGH" : sim.PlayerDead ? "dead" : "stuck")} past {rifles[n]}, {Where(sim)}, {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}";
        });

        output.WriteLine($"one left, {clearance}:\n  {string.Join("\n  ", ends)}");
        Assert.All(ends, end => Assert.StartsWith("THROUGH", end));
    }

    /// <summary>Upright, unsilenced, and shooting whoever shows: what is left when it has gone wrong.</summary>
    [Theory]
    [InlineData("the gardens", "agent", "average", 5)]
    [InlineData("the gardens", "secret", "good", 5)]
    [InlineData("the gardens", "covert", "near-perfect", 3)]
    [InlineData("the attic and upstairs", "agent", "average", 5)]
    [InlineData("the attic and upstairs", "secret", "good", 5)]
    [InlineData("the attic and upstairs", "covert", "near-perfect", 3)]
    [InlineData("down to the study", "agent", "average", 5)]
    [InlineData("down to the study", "secret", "good", 5)]
    [InlineData("down to the study", "covert", "near-perfect", 3)]
    [InlineData("underneath", "agent", "average", 5)]
    [InlineData("underneath", "secret", "good", 5)]
    [InlineData("underneath", "covert", "near-perfect", 3)]
    public void EveryStretch_CanBeFought(string name, string clearance, string player, int atLeast)
    {
        const int runs = 12;
        Stretch stretch = Find(name);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Begin(Difficulty.Find(clearance), stretch, (uint)n + 1u);
            double from = sim.Seconds;
            LairFighter bot = new(sim, skill, (uint)n + 1u, 1) { PullsTheTrigger = true, EngageMetres = skill.AimErrorDegrees > 3f ? 11f : 20f };
            bool through = stretch.Way.All(place => bot.GoTo(place.X, place.Z, floorY: place.Y));
            ends[n] = $"{(through ? "THROUGH" : sim.PlayerDead ? "dead" : "stuck")} {Where(sim)} after {sim.Seconds - from:0} s, {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, down {sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown)}, alarm {sim.Guards.AlarmOn}";
        });

        output.WriteLine($"{name} {clearance}/{player}:\n  {string.Join("\n  ", ends)}");
        int won = ends.Count(end => end.StartsWith("THROUGH", StringComparison.Ordinal));
        Assert.True(won >= atLeast, $"{name} on {clearance}, {player}: {won} in {runs}; {atLeast} were asked.");
    }

    /// <summary>How far a hand wanders behind a scope, in degrees, where the skill's own error is from the hip. First guesses.</summary>
    private static float ScopedError(BotSkill skill) => skill.AimErrorDegrees > 3f ? 0.5f : skill.AimErrorDegrees > 1f ? 0.28f : 0.08f;

    /// <summary>From where it stands: each rifle in sight in turn, a breath and a shot at a time, until nobody more shows.</summary>
    private static void ShootWhatShows(GameSim sim, int slot, float errorDegrees, float reaction, SimRandom hand)
    {
        for (int i = 0; i < 60 && sim.Weapons.CurrentIndex != slot; i++)
        {
            sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
        }

        Idle(sim, 1f, CommandButtons.Aim);
        for (int shots = 0; shots < 12 && !sim.PlayerDead; shots++)
        {
            int target = -1;
            foreach (string id in Mansion.Snipers)
            {
                int figure = LairRun.Figure(sim.Level, id);
                FigureState body = sim.Figures.States[figure];
                target = target < 0 && !body.Absent && !body.IsDown && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, body.Position + Vector3.UnitY * 1.2f, sim.Player.Room) ? figure : target;
            }

            if (target < 0)
            {
                return;
            }

            Vector2 wander = hand.NextInDisc() * errorDegrees * MathF.PI / 180f;
            int wait = (int)((reaction + 0.8f) * 60f);
            for (int i = 0; i < 400; i++)
            {
                Vector3 to = sim.Figures.States[target].Position + Vector3.UnitY * 1.2f - sim.ViewEye;
                float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) + wander.X - sim.Player.Yaw, MathF.Tau);
                float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) + wander.Y - sim.Player.Pitch;
                bool fire = i > wait && MathF.Abs(yaw) + MathF.Abs(pitch) < 0.0005f && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready && sim.Weapons.Current is { Magazine: > 0 };
                sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.05f, 0.05f), Math.Clamp(pitch, -0.05f, 0.05f), CommandButtons.Aim | (fire ? CommandButtons.Fire : CommandButtons.None)), Step);
                if (fire)
                {
                    break;
                }
            }
        }
    }

    /// <summary>Every rifle brought down from the rise with the Longacre, walking along the front of it from one gap in the trees to the next.</summary>
    [Theory]
    [InlineData("agent", "average", 5)]
    [InlineData("secret", "good", 5)]
    [InlineData("covert", "near-perfect", 3)]
    public void TheRifles_CanBeTakenFromTheRise(string clearance, string player, int atLeast)
    {
        const int runs = 12;
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Bays.NewSim(Built, Mansion.Bay, Difficulty.Find(clearance), seed: (uint)n + 1u);
            Idle(sim, 1f, CommandButtons.None);
            int slot = sim.Weapons.SlotOf("longacre_s");
            Assert.True(slot >= 0);
            LairFighter bot = new(sim, skill, (uint)n + 1u, slot + 1) { FightsWhen = static () => false };
            SimRandom hand = new((uint)n * 7919u + 3u);
            bool Done() => sim.Mission.StateOf("snipers") == ObjectiveState.Done;
            foreach (float x in (float[])[22f, 12f, 6f, 16f, 28f, 34f, 38f, 22f])
            {
                if (Done() || !bot.GoTo(x, 93f, floorY: Mansion.RiseY))
                {
                    break;
                }

                ShootWhatShows(sim, slot, ScopedError(skill), skill.ReactionSeconds, hand);
            }

            ends[n] = $"{(Done() ? "THROUGH" : "not")} after {sim.Seconds:0} s, {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, left {string.Join(' ', Mansion.Snipers.Where(id => sim.Figures.States[LairRun.Figure(sim.Level, id)] is { IsDown: false, Absent: false }))}, rounds {sim.Weapons.Slots[slot].Magazine}+{sim.Weapons.Slots[slot].Reserve}";
        });

        output.WriteLine($"rifles {clearance}/{player}:\n  {string.Join("\n  ", ends)}");
        int won = ends.Count(end => end.StartsWith("THROUGH", StringComparison.Ordinal));
        Assert.True(won >= atLeast, $"The rifles on {clearance}, {player}: {won} in {runs}; {atLeast} were asked.");
    }
}
