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

    private static readonly Vector3 PantryStart = new(35f, 0f, 21f);

    private static Stretch Find(string name) => name switch
    {
        "the gardens" => new(new Vector3(22f, 0f, 78f),
            [(10f, 76.5f, 0f), (0f, 72f, 0f), (-4f, 63f, 0f), (-4f, 59.5f, -Mansion.CanalDeep), (-4f, 55f, 0f), (-8f, 47f, 0f), (0f, 38f, 0f), (5.9f, 36f, 0f)], []),
        "the attic and upstairs" => new(new Vector3(6.5f, Mansion.AtticY, 30.6f),
            [(8f, 23f, Mansion.AtticY), (25f, 14f, Mansion.AtticY), (26f, 9f, Mansion.AtticY), (21.4f, 1.2f, Mansion.AtticY), (13.5f, 2f, Mansion.UpperY), (13.5f, 3.6f, Mansion.UpperY), (13.5f, 6.2f, Mansion.UpperY), (10.6f, 6.2f, Mansion.UpperY), (1.2f, 5.7f, Mansion.UpperY), (9f, 7f, Mansion.UpperY), (9f, 9.2f, Mansion.UpperY), (8f, 10f, Mansion.UpperY), (5.8f, 10f, Mansion.UpperY), (3.4f, 11.2f, Mansion.UpperY), (3.4f, 13f, Mansion.UpperY),
             (6f, 18f, Mansion.UpperY), (6f, 19.4f, Mansion.UpperY), (6.4f, 21f, Mansion.UpperY), (7f, 24f, Mansion.UpperY), (9f, 26.4f, Mansion.UpperY), (9f, 28f, Mansion.UpperY), (9.6f, 30.4f, Mansion.UpperY), (13f, 30.2f, Mansion.UpperY), (20f, 29.4f, Mansion.UpperY),
             (25.2f, 28.8f, Mansion.UpperY), (27.4f, 28.8f, Mansion.UpperY), (31.2f, 28.8f, Mansion.UpperY), (33.4f, 28.6f, Mansion.UpperY), (34.8f, 24f, Mansion.UpperY), (36f, 23f, Mansion.UpperY), (36f, 21.2f, Mansion.UpperY), (36f, 18.2f, Mansion.UpperY), (42.7f, 13.7f, Mansion.UpperY), (34f, 17f, Mansion.UpperY),
             (30.4f, 17f, Mansion.UpperY), (30f, 11f, Mansion.UpperY), (30.8f, 10f, Mansion.UpperY), (34f, 10f, Mansion.UpperY), (41.9f, 4f, Mansion.UpperY)], []),
        "down to the pantry" => new(new Vector3(34f, Mansion.UpperY, 10f),
            [(30f, 10f, Mansion.UpperY), (30f, 24f, Mansion.UpperY), (22f, 23.6f, Mansion.UpperY), (22f, 15f, 0f), (25.6f, 13.4f, 0f), (30f, 9.5f, 0f), (33.6f, 9.5f, 0f), (41f, 9.8f, 0f), (41f, 12.6f, 0f), (34f, 13f, 0f), (34f, 17.4f, 0f), (35f, 18.8f, 0f), (35f, 20.8f, 0f),
             (33.7f, 21.8f, 0f)], ["alarms"]),
        "round to the study" => new(PantryStart,
            [(33.7f, 21.8f, 0f), (34.5f, 23.8f, 0f), (34.4f, 25.6f, 0f), (32.95f, 26.4f, 0f), (33f, 29f, 0f), (31.4f, 28.6f, 0f), (27.2f, 26.6f, 0f), (17f, 26.6f, 0f), (13f, 28.5f, 0f), (10.7f, 28.5f, 0f), (10.4f, 25f, 0f), (6f, 23.8f, 0f), (6.4f, 21.2f, 0f),
             (8f, 19f, 0f), (8f, 13.8f, 0f), (6.2f, 13.2f, 0f), (6f, 11f, 0f), (2f, 8.6f, 0f)], ["alarms"]),
        _ => new(new Vector3(-2f, 0f, 5.5f),
            [(-1.9f, 14.5f, Mansion.BaseY), (1.6f, 14.2f, Mansion.BaseY), (8.6f, 14.2f, Mansion.BaseY), (11f, 14.2f, Mansion.BaseY), (12.9f, 18f, Mansion.BaseY), (15.5f, 18f, Mansion.BaseY), (19f, 18.5f, Mansion.BaseY), (19f, 21.8f, Mansion.BaseY), (23.6f, 22f, Mansion.BaseY), (24f, 24.6f, Mansion.BaseY), (35.6f, 25.4f, Mansion.BaseY), (36f, 27.5f, Mansion.BaseY)], ["alarms"]),
    };

    private static GameSim Begin(Difficulty difficulty, Stretch stretch, uint seed, Level? level = null)
    {
        GameSim sim = Bays.NewSim(level ?? NoRifles, Mansion.Bay, difficulty, seed: seed);
        Idle(sim, 0.5f, CommandButtons.None);

        // Whoever is past the security room has dealt with the alarms, and with the men who sat over them; and whoever stands in the
        // pantry with the study still to come has dealt with the butler, whose it is.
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
            foreach (string id in (string[])["security.watch", "security.second", .. stretch.Start.X == PantryStart.X ? (string[])["butler"] : []])
            {
                sim.Guards.OnSlashed(LairRun.Figure(sim.Level, id), sim.Player.Position, 500f, sim.Seconds, sim.Events, 500f);
            }

            sim.Guards.Frozen = frozen;
            sim.Devices.Paused = false;
        }

        if (stretch.Start == PantryStart)
        {
            // Got upstairs, from beside a bed.
            sim.Devices.Give(ItemKind.Card, CardLevel.Amber);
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

    /// <summary>Goes to the next place, and there puts its card to any reader within reach.</summary>
    private static bool Reach(GameSim sim, LairFighter bot, (float X, float Z, float Y) place)
    {
        if (!bot.GoTo(place.X, place.Z, floorY: place.Y))
        {
            return false;
        }

        for (int i = 0; i < sim.Level.Def.Devices.Count; i++)
        {
            DeviceDef reader = sim.Level.Def.Devices[i];
            int door = sim.Devices.Status[i].Door;
            if (reader.Kind == DeviceKind.CardReader && door >= 0 && sim.State.DoorLocked[door] && Vector3.Distance(reader.Position, new Vector3(place.X, place.Y + 1.3f, place.Z)) < 1.6f)
            {
                return bot.Use(reader.Position.X, reader.Position.Z, reader.Position.Y - place.Y, 8f, () => !sim.State.DoorLocked[door]);
            }
        }

        return true;
    }

    private static bool Faced(GameSim sim) => sim.Guards.All.Any(guard =>
    {
        FigureState body = sim.Figures.States[guard.Figure];
        Vector3 to = sim.Player.Position - body.Position;
        return !body.Absent && !body.IsDown && to.Length() < 26f
            && MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau)) < 80f * MathF.PI / 180f
            && sim.Level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.62f, sim.Player.Eye, body.Room);
    });

    /// <summary>Whether a silenced shot here would wake somebody: nobody who means to go unnoticed fires one.</summary>
    private static bool BesideASleeper(GameSim sim) => sim.People.All.Any(person => person.Def.Clip == "asleep" && sim.Figures.States[person.Figure] is FigureState body
        && body.Room == sim.Player.Room && Vector3.Distance(body.Position, sim.Player.Position) < new SleepersDef([]).QuietShotMetres);

    private static string Where(GameSim sim) => $"at {sim.Player.Position:0.0} in {(sim.Player.Room < 0 ? "nowhere" : sim.Level.Rooms[sim.Player.Room].Def.Id)}";

    private static string NoticedBy(GameSim sim) => string.Join(" and ", sim.Guards.All.Where(guard => guard.HasSpotted && !sim.Figures.States[guard.Figure].IsDown).Take(2).Select(guard => sim.Level.Figures[guard.Figure].Def.Id));

    /// <summary>Crouched and silenced; half the time it shoots whoever it sees, and half it leaves everybody be. It waits for a back to turn.</summary>
    [Theory]
    [InlineData("the gardens", "agent", 12, 2)]
    [InlineData("the attic and upstairs", "agent", 12, 2)]
    [InlineData("down to the pantry", "agent", 12, 2)]
    [InlineData("round to the study", "agent", 12, 2)]
    [InlineData("underneath", "agent", 12, 2)]
    [InlineData("the gardens", "secret", 12, 2)]
    [InlineData("the attic and upstairs", "secret", 12, 2)]
    [InlineData("down to the pantry", "secret", 12, 2)]
    [InlineData("round to the study", "secret", 12, 2)]
    [InlineData("underneath", "secret", 12, 2)]
    [InlineData("the gardens", "covert", 24, 4)]
    [InlineData("the attic and upstairs", "covert", 24, 4)]
    [InlineData("down to the pantry", "covert", 24, 4)]
    [InlineData("round to the study", "covert", 24, 4)]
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
            if (n % 2 == 0)
            {
                // Whoever fires silenced rounds has put one through the camera by the guest room (MansionHouseTests shows that it can be done).
                Vector3 lens = sim.Level.Def.Devices.Single(device => device.Id == Mansion.Cameras[2]).Position;
                sim.Devices.OnBulletPassed(lens - Vector3.UnitZ, lens + Vector3.UnitZ, sim.Events, sim.Messages);
            }

            bool Noticed() => sim.Guards.AlarmOn || sim.Guards.All.Any(guard => guard.HasSpotted && !sim.Figures.States[guard.Figure].IsDown);
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n + 1u, 1)
            {
                PullsTheTrigger = true, FightsWhen = n % 2 == 0 ? () => !BesideASleeper(sim) : static () => false, Always = CommandButtons.Crouch, Stop = Noticed,
            };
            ends[n] = "through";
            foreach ((float x, float z, float y) in stretch.Way)
            {
                for (float t = 0f; t < WaitSeconds && Faced(sim) && !Noticed(); t += Step)
                {
                    Idle(sim, Step / 2f, CommandButtons.Crouch);
                }

                if (!Reach(sim, bot, (x, z, y)))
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

    /// <summary>"scent you out a bit more readily, forcing you to use biscuits": most who creep over the gardens are smelt, whoever is smelt and stays put is run down, hedges or no, and a biscuit apiece is the end of it.</summary>
    [Fact]
    public void TheDogs_FindWhoeverCrossesTheGardens()
    {
        const int runs = 12;
        Stretch stretch = Find("the gardens");
        (bool Smelt, bool Found, bool Fed, bool Wet)[] ends = new (bool, bool, bool, bool)[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            GameSim sim = Begin(Difficulty.SecretAgent, stretch, (uint)(n + 1) * 17u);
            bool Smelt() => sim.Dogs.Any(dog => dog.Mood == DogMood.Tracking);
            LairFighter bot = new(sim, BotSkill.NearPerfect with { Strafes = false }, (uint)n + 1u, 1) { FightsWhen = static () => false, Always = CommandButtons.Crouch, Stop = Smelt };
            foreach ((float x, float z, float y) in stretch.Way)
            {
                if (!bot.GoTo(x, z, floorY: y))
                {
                    break;
                }
            }

            ends[n].Smelt = Smelt();
            for (int i = 0; i < 60 * 8 && !ends[n].Found && !sim.PlayerDead; i++)
            {
                Idle(sim, Step / 2f, CommandButtons.Crouch);
                ends[n].Found |= sim.Dogs.Any(dog => dog.HasFound);
                Assert.DoesNotContain(sim.Dogs, dog => dog.Position.Z is > 58.1f and < 60.9f);
            }

            // Standing in the canal is as good as a biscuit.
            ends[n].Wet = !ends[n].Found && sim.Level.Rooms[sim.Player.Room].Def.Id == Mansion.Canal;

            if (ends[n].Found && !sim.PlayerDead)
            {
                int dog = Enumerable.Range(0, sim.Dogs.Count).First(i => sim.Dogs[i].HasFound), slot = sim.Weapons.SlotOf("biscuit");
                Idle(sim, 0.1f, CommandButtons.Crouch);
                sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
                for (int i = 0; i < 60 * 4 && !ends[n].Fed; i++)
                {
                    Vector3 to = sim.Dogs[dog].Position - sim.ViewEye;
                    bool ready = sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready;
                    sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch, ready && i % 90 == 60 ? CommandButtons.Fire : CommandButtons.None), Step);
                    ends[n].Fed = sim.Dogs[dog].Mood is DogMood.Fetching or DogMood.Eating;
                }
            }
        });

        int smelt = ends.Count(end => end.Smelt && !end.Wet), found = ends.Count(end => end.Found), fed = ends.Count(end => end.Fed);
        output.WriteLine($"of {runs}: smelt {smelt}, run down {found}, fed {fed}");
        Assert.True(smelt >= runs / 2, $"smelt {smelt} of {runs}");
        Assert.True(found >= smelt - 1, $"run down {found} of the {smelt} smelt");
        Assert.True(fed >= found - 1, $"fed {fed} of the {found} run down");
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
    [InlineData("down to the pantry", "agent", "average", 5)]
    [InlineData("round to the study", "agent", "average", 5)]
    [InlineData("down to the pantry", "secret", "good", 5)]
    [InlineData("round to the study", "secret", "good", 5)]
    [InlineData("down to the pantry", "covert", "near-perfect", 3)]
    [InlineData("round to the study", "covert", "near-perfect", 3)]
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
            bool through = stretch.Way.All(place => Reach(sim, bot, place));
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
