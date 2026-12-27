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

/// <summary>
/// RAID fought (R43): everyone live, and a bot that goes the whole way and shoots whoever it sees
/// (<see cref="LairFighter"/>). In the lift it stands behind the car's front wall between shots, as anybody
/// would; everywhere else it uses no cover and throws nothing, so a stage it wins a person wins.
/// </summary>
public sealed class RaidFightTests(ITestOutputHelper output)
{
    /// <summary>One run: how far it got, and what it had left at each stage.</summary>
    private sealed record Run(bool Won, string Where, string Log, float Seconds, bool Called);

    private static Run FightThrough(Level level, Difficulty difficulty, BotSkill skill, uint seed)
    {
        GameSim sim = Bays.NewSim(level, Raid.Bay, difficulty, seed: seed * 31u + 5u);
        LairFighter bot = new(sim, skill, seed, weapon: 2);
        List<string> log = [];
        string where = "the start";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} at {sim.Seconds:0} s: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Guards.All.Count(g => g.Mind == GuardMind.Down)} lying, call out {sim.CallIsOut}, alarm {sim.Guards.AlarmOn}, {sim.Weapons.Current?.Definition.Id} {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}, at {sim.Player.Position:0.0}");
            return done;
        }

        bool To(float y, params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z, floorY: y));
        bool Work(string device, float y, (float X, float Z) from, (float X, float Z) at, float seconds, Func<bool> done)
        {
            for (int i = 0; i < 5 && !done(); i++)
            {
                _ = To(y, from) && bot.Use(at.X, at.Z, 1.2f, seconds, done);
            }

            return done();
        }

        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(level, id)].Opened;
        float ten = Raid.FloorY(Raid.Offices), eleven = Raid.FloorY(Raid.Operations), twelve = Raid.FloorY(Raid.VaultFloor), thirteen = Raid.FloorY(Raid.Directors), roof = Raid.FloorY(Raid.Roof);

        // In the car: behind the wall beside the doors, and out from it in turns to shoot.
        bool Ride()
        {
            int stop = -1;
            float hidden = 0f, open = 0f, had = sim.Vitals.Health + sim.Vitals.Armour;
            bool wasDucked = true;
            for (int i = 0; i < 60 * 200 && sim.Lift != LiftStage.Arrived && !sim.PlayerDead;)
            {
                double before = sim.Seconds;
                float has = sim.Vitals.Health + sim.Vitals.Armour;
                hidden += wasDucked ? had - has : 0f;
                open += wasDucked ? 0f : had - has;
                had = has;
                wasDucked = sim.Seconds % 5.0 < 2.2;
                if (sim.LiftStop != stop)
                {
                    stop = sim.LiftStop;
                    log.Add($"    at stop {stop}: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}; lost so far {hidden:0} behind the wall and {open:0} in the doorway");
                }

                bool ducked = sim.Seconds % 5.0 < 2.2 || sim.Lift != LiftStage.Stopped;
                if (ducked)
                {
                    // Facing the doors, right is west: across to behind the trolley, close up to it, and down.
                    float off = MathF.IEEERemainder(MathF.PI - sim.Player.Yaw, MathF.Tau);
                    System.Numerics.Vector2 to = new((sim.Player.Position.X - 19.1f) * 4f, (-1.45f - sim.Player.Position.Z) * 4f);
                    sim.Step(new PlayerCommand(System.Numerics.Vector2.Clamp(to, -System.Numerics.Vector2.One, System.Numerics.Vector2.One), Math.Clamp(off, -0.2f, 0.2f), Math.Clamp(-sim.Player.Pitch, -0.1f, 0.1f), CommandButtons.Reload | CommandButtons.Crouch), RaidRun.Step);
                }
                else if (MathF.Abs(sim.Player.Position.X - 20f) > 0.5f)
                {
                    float off = MathF.IEEERemainder(MathF.PI - sim.Player.Yaw, MathF.Tau);
                    sim.Step(new PlayerCommand(new System.Numerics.Vector2(-MathF.Sign(20f - sim.Player.Position.X), 0f), Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), RaidRun.Step);
                }
                else
                {
                    bot.Hold(0.25f, () => sim.Lift != LiftStage.Stopped);
                }

                i += Math.Max(1, (int)Math.Round((sim.Seconds - before) * 60.0));
            }

            float nearest = sim.Guards.All.Where(g => sim.Guards.CanFight(Array.IndexOf(sim.Guards.All.ToArray(), g))).Select(g => System.Numerics.Vector3.Distance(sim.Figures.States[g.Figure].Position, sim.Player.Position)).DefaultIfEmpty(99f).Min();
            log.Add($"    lost {hidden:0} behind the wall and {open:0} in the doorway; the nearest man {nearest:0.0} m off, {sim.LiftSeconds:0} s into {sim.Lift}");
            return sim.Lift == LiftStage.Arrived && !sim.PlayerDead;
        }

        // The dial is for the hands, and has its own tests: here the numbers are known.
        bool Safe() => Work(Raid.Safe, twelve, (34.8f, 16.25f), (35.4f, 16.25f), 6f, () =>
        {
            if (sim.Devices.Mode == ScreenMode.Safe)
            {
                Dial(sim);
            }

            return Opened(Raid.Safe);
        });

        bool won =
            Stage("the dock", () => To(0f, (6f, 38f), (6f, 29.4f), (32f, 11f)) && bot.GoTo(43.3f, 30.3f, floorY: Raid.DeckOneY))
            && Stage("the upper deck", () => To(Raid.DeckOneY, (34f, 30.3f), (12f, 30.3f), (8f, 11f)) && bot.GoTo(-3.3f, 30.3f, floorY: Raid.DeckTwoY))
            && Stage("the lower deck", () => To(Raid.DeckTwoY, (4f, 30.3f), (12f, 30.3f), (31.6f, 27.7f), (31.6f, 11f), (28.6f, 6f)))
            && Stage("lift control", () => Work(Raid.Controller, Raid.DeckTwoY, (15f, 4f), (14.06f, 4f), 12f, () => Opened(Raid.Controller)))
            && Stage("the car", () => bot.Hold(20f, () => sim.Lift == LiftStage.Boarding) && To(Raid.DeckTwoY, (24.4f, 6.4f), (23.2f, 6.4f), (20.4f, 1.5f)) && To(Raid.DeckTwoY, (20.4f, -1.5f)))
            && Stage("the lift", Ride)
            && Stage("ten", () => To(ten, (20.4f, 2f), (18f, 6.2f), (16.9f, 4.4f), (20f, 7f), (20f, 11f), (33f, 11f), (33f, 7f), (35f, 3f)) && bot.GoTo(37.3f, 4f, floorY: eleven))
            && Stage("eleven", () => To(eleven, (34f, 3f), (31f, 7f), (31f, 11f), (17f, 11.6f), (14f, 20.5f), (10.9f, 20.5f), (7f, 11f), (7f, 7f), (5f, 3f)) && bot.GoTo(2.7f, 4f, floorY: twelve))
            && Stage("twelve", () => To(twelve, (5f, 3f), (9f, 7f), (9f, 11f), (8.6f, 14f), (9.4f, 20.5f), (18f, 20.5f), (20f, 16.25f)))
            && Stage("the beams", () => bot.Hold(20f, () => sim.BeamsHeldOff) && To(twelve, (33f, 16.25f)))
            && Stage("the safe", () => Safe() && bot.Hold(2f, () => sim.Devices.Quest.Contains(Raid.Plans)))

            // The men sent after the plans are fought from the vault first; then the beams, with care; then on, whether or not that worked.
            && Stage("back over the beams", () => (bot.Hold(14f, () => false) | true) && To(twelve, (32f, 16.25f)) && (RaidRun.CrossBack(sim) | true) && To(twelve, (20f, 16.25f)))
            && Stage("the east stair", () => To(twelve, (19f, 11f), (19f, 6.4f), (32f, 6.4f), (34f, 3f)) && bot.GoTo(37.3f, 4f, floorY: thirteen))
            && Stage("thirteen", () => To(thirteen, (34f, 3f), (27.5f, 10f), (27.5f, 14f), (12.5f, 15f), (12.5f, 10f), (5f, 3f)) && bot.GoTo(2.7f, 12.6f, floorY: roof))
            && Stage("the roof", () => To(roof, (8f, 12.6f), (24f, 12.6f), (37f, 12f)))
            && Stage("the edge", () => To(roof, (39f, 12f)));

        // Agent asks for nothing but this. The harder clearances' extras are walked by hand elsewhere, so
        // there the gate stays shut to this bot, and getting to it alive is what counts.
        if (won && difficulty == Difficulty.Find("agent"))
        {
            _ = new WalkerBot(sim).WalkTo(43f, 12f, seconds: 6f);
            TowerTests.Run(sim, 10f, () => sim.Mission.Outcome != MissionOutcome.Playing);
            won = sim.Mission.Outcome == MissionOutcome.Complete;
        }

        log.Add($"  {sim.Mission.Outcome}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; {bot.FightSeconds:0} s with somebody in view");
        return new Run(won, where, string.Join(Environment.NewLine, log), (float)sim.Seconds, sim.CallIsOut);
    }

    private static int Index(Level level, string figure) => Enumerable.Range(0, level.Def.Figures.Count).First(i => level.Def.Figures[i].Id == figure);

    /// <summary>
    /// Gavin's Covert goal "must be possible": down to the lift controls with everybody live on the hardest
    /// clearance, the silenced pistol in hand, and no call out by the time the worm is in.
    /// </summary>
    [Fact]
    public void OnCovert_LiftControl_CanBeReached_BeforeAnyCallGetsOut()
    {
        const int runs = 12, atLeast = 4;
        Level level = RaidRun.Build();
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == "near-perfect");
        string[] done = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            GameSim sim = Bays.NewSim(level, Raid.Bay, Difficulty.Find("covert"), seed: (uint)i * 31u + 36u);
            List<string> calls = [];
            int caller = -1;
            void Watch()
            {
                if (sim.Caller != caller && sim.Caller >= 0)
                {
                    FigureState him = sim.Figures.States[sim.Guards.All[sim.Caller].Figure];
                    calls.Add($"{level.Def.Figures[sim.Guards.All[sim.Caller].Figure].Id} at {System.Numerics.Vector3.Distance(him.Position, sim.Player.Position):0} m, {sim.Seconds:0.0} s");
                }

                if (sim.CallIsOut && calls.Count > 0 && !calls[^1].StartsWith("OUT", StringComparison.Ordinal))
                {
                    calls.Add($"OUT {sim.Seconds:0.0} s");
                }

                caller = sim.Caller;
            }

            LairFighter bot = new(sim, skill, (uint)i + 1u, weapon: 1) { AfterStep = Watch, Gait = CommandButtons.Walk | CommandButtons.Reload, FightsWhen = () => sim.Caller >= 0 };
            bool To(float y, params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z, floorY: y));
            int worm = TowerTests.Device(level, Raid.Controller);

            // At the foot of a ramp, out of sight: waits until neither round is near the south side, which is the way across. If he is seen after all, waiting is over.
            bool Away(params string[] ids)
            {
                int[] figures = [.. ids.Select(id => Index(level, id))];
                _ = bot.Hold(60f, () => sim.Caller >= 0 || figures.All(figure => sim.Figures.States[figure].IsDown || sim.Figures.States[figure].Position.Z < 19f));
                return true;
            }

            _ = To(0f, (6f, 38f), (6f, 31.5f), (34f, 31.5f), (38f, 28f), (38f, 14f)) && bot.GoTo(43.3f, 30.3f, floorY: Raid.DeckOneY)
                && Away("p1.1", "p1.2") && To(Raid.DeckOneY, (34f, 30.3f), (12f, 30.3f), (8f, 11f)) && bot.GoTo(-3.3f, 30.3f, floorY: Raid.DeckTwoY)
                && Away("p2.1", "p2.2") && To(Raid.DeckTwoY, (4f, 30.3f), (12f, 30.3f), (31.6f, 27.7f), (31.6f, 11f), (28.6f, 6f), (15f, 4f))
                && bot.Use(14.06f, 4f, 1.2f, 12f, () => sim.Devices.Status[worm].Opened);
            lock (done)
            {
                output.WriteLine($"#{i + 1}: {calls.Count} calls begun: {string.Join("; ", calls)}");
            }

            done[i] = sim.PlayerDead ? "dead" : sim.CallIsOut ? "called in" : sim.Mission.StateOf("undetected") == ObjectiveState.Done ? "undetected" : "stuck";
        });
        output.WriteLine(string.Join(", ", done));
        Assert.True(done.Count(end => end == "undetected") >= atLeast, string.Join(", ", done));
    }

    /// <summary>Sets the safe's numbers, if nobody interrupts.</summary>
    private static void Dial(GameSim sim)
    {
        const float perStep = 8f / Devices.DialMarksPerRadian * RaidRun.Step;
        foreach (int mark in sim.Level.Def.Devices[TowerTests.Device(sim.Level, Raid.Safe)].Combination!)
        {
            for (int i = 0; i < 900 && sim.Devices.Mode == ScreenMode.Safe && MathF.Abs(MathF.IEEERemainder(sim.Devices.Dial - mark, Devices.DialMarks)) > 0.12f; i++)
            {
                float off = MathF.IEEERemainder(mark - sim.Devices.Dial, Devices.DialMarks);
                sim.Step(new PlayerCommand(System.Numerics.Vector2.Zero, -MathF.Sign(off) * MathF.Min(perStep, MathF.Abs(off) / Devices.DialMarksPerRadian), 0f, CommandButtons.None), RaidRun.Step);
            }

            TowerTests.Run(sim, 0.5f);
        }
    }

    [Theory]
    [InlineData("agent", "average", 8, 4)]
    [InlineData("secret", "good", 8, 2)]
    [InlineData("covert", "near-perfect", 8, 3)]
    public void TheWholeWay_CanBeFoughtThrough(string clearance, string player, int runs, int atLeast)
    {
        Level level = RaidRun.Build();
        Difficulty difficulty = Difficulty.Find(clearance);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        if (Environment.GetEnvironmentVariable("SILVERSIGHT_FIGHT_RUNS") is { Length: > 0 } more)
        {
            // Asked for more, to measure with: the share that is asked for stays the same.
            (atLeast, runs) = (atLeast * int.Parse(more) / runs, int.Parse(more));
        }

        Run[] done = new Run[runs];

        // Side by side, but not so many that the rest of the suite starves.
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = FightThrough(level, difficulty, skill, (uint)i + 1u));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "OUT" : "stopped in " + done[i].Where)} at {done[i].Seconds:0} s, call out {done[i].Called}");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}: out {won} times in {runs}.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} got out {won} times in {runs}; {atLeast} were asked.");
    }
}
