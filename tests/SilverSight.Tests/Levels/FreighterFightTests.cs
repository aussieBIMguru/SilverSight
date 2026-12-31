using System.Numerics;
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

/// <summary>
/// FREIGHTER against her live crew (R34): each stage gone through by a bot that walks the way and, when
/// it sees anyone, stands where it is and shoots, on Agent, with only that stage's people aboard; and
/// the ways a stranger would try to get round a stage.
/// </summary>
public sealed class FreighterFightTests(ITestOutputHelper output)
{
    /// <summary>A stage to fight: where the player stands as it begins, whose ids begin with what, and the way through it.</summary>
    private sealed record Stage(string Name, Vector3 At, float YawDegrees, string[] Prefixes, (float X, float Z)[] Way);

    private static readonly Stage[] Stages =
    [
        new("the foredeck", new Vector3(Freighter.Start.X, Freighter.MainY, Freighter.Start.Y), -90f, ["fore.", "party.3."],
            [.. FreighterPlayTests.ToTheBosun, (18.3f, 7.4f)]),
        new("the first hold", new Vector3(30.4f, Freighter.HoldY, 6.3f), -90f, ["hold1.", "party.4."], FreighterPlayTests.ThroughTheFirstHold),
        new("the second hold", new Vector3(49f, Freighter.HoldY, 11.5f), -90f, ["hold2."], [.. FreighterPlayTests.ToTheGear]),
        new("the deck cargo", new Vector3(77.4f, Freighter.MainY, 10.3f), -90f, ["cargo.", "top."], FreighterPlayTests.OverTheCargo),
        new("the house", new Vector3(100.8f, Freighter.UpperY, 8f), -90f, ["gallery.", "alley.", "mess.", "wireless.", "house.", "engine.", "party.7."],
            [.. FreighterPlayTests.ToTheMaster, .. FreighterPlayTests.ToTheBridgeDoor]),
        new("the bridge", new Vector3(124.7f, Freighter.BridgeY, 10.3f), 90f, ["passage.", "bridge."], [(111.3f, 10.5f), (109.2f, 10.3f), (106.2f, 10f), (105.5f, 9.5f)]),
    ];

    private static bool Belongs(Stage stage, string id) => stage.Prefixes.Any(prefix => id.StartsWith(prefix, StringComparison.Ordinal));

    /// <summary>
    /// Goes through one stage once: along its way, stopping to shoot whenever anyone is in sight. Won if
    /// the end of the way is reached alive.
    /// </summary>
    private static (bool Won, string Report) Fight(Level level, Stage stage, BotSkill skill, uint seed)
    {
        GameSim sim = Bays.NewSimAt(level, Freighter.Bay, Difficulty.Agent, stage.At, stage.YawDegrees * MathF.PI / 180f);
        List<int> figures = [];
        foreach (GuardState guard in sim.Guards.All)
        {
            if (Belongs(stage, guard.Id))
            {
                figures.Add(guard.Figure);
                continue;
            }

            sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
            sim.Figures.States[guard.Figure].Health = 0f;
            sim.Figures.States[guard.Figure].Absent = true;
        }

        // Every door on the way is taken as opened: this is the fight, not the errands.
        for (int door = 0; door < level.Doors.Count; door++)
        {
            sim.State.DoorLocked[door] = false;
        }

        FighterBot bot = new(sim, skill, seed, weapon: sim.Weapons.SlotOf(Arsenal.KriegQuiet.Id) + 1);
        int next = 0;
        long steps = 0;
        float stuck = 0f;
        Vector3 last = sim.Player.Position;
        for (int i = 0; i < 240 * 60 && !sim.PlayerDead && next < stage.Way.Length; i++)
        {
            PlayerCommand command;
            if (i == 0 || bot.SeesSomeone)
            {
                command = bot.Next();
            }
            else
            {
                Vector2 to = new Vector2(stage.Way[next].X, stage.Way[next].Z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                if (to.Length() < 0.35f)
                {
                    next++;
                    continue;
                }

                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                CommandButtons buttons = CommandButtons.None;
                int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && ++steps % 20 == 0)
                {
                    buttons |= CommandButtons.Use;
                }

                command = new PlayerCommand(MathF.Abs(off) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.25f, 0.25f), -sim.Player.Pitch * 0.2f, buttons);
            }

            sim.Step(command, FighterBot.Step);
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();

            // Shoved off the way by a fight and caught on a corner: go back a point.
            stuck = Vector3.Distance(last, sim.Player.Position) < 0.002f && !bot.SeesSomeone ? stuck + FighterBot.Step : 0f;
            last = sim.Player.Position;
            if (stuck > 3f && next > 0)
            {
                next--;
                stuck = 0f;
            }
        }

        bool won = !sim.PlayerDead && next >= stage.Way.Length;
        int down = figures.Count(figure => sim.Figures.States[figure].IsDown);
        return (won, $"{stage.Name}, {skill.Name} #{seed}: {(won ? "through" : sim.PlayerDead ? "died" : "ran out of time")} at {sim.Seconds:0} s, {down} of {figures.Count} down, health {sim.Vitals.Health:0}, armour {sim.Vitals.Armour:0}, at {sim.Player.Position.X:0.0}, {sim.Player.Position.Z:0.0}.");
    }

    [Fact]
    public void EveryStage_IsAFightABotThatStandsAndShootsCanWin_OnAgent()
    {
        // A bot that stands in the open and shoots is a poor player: it takes no cover and never falls
        // back. If it never gets through a stage, no person would enjoy it; where it gets through
        // sometimes, a person who uses the cover will get through more often.
        Level level = FreighterTests.Build();
        int stagesWon = 0;
        foreach (Stage stage in Stages)
        {
            int average = 0, good = 0;
            foreach (BotSkill skill in (BotSkill[])[BotSkill.Average, BotSkill.Good])
            {
                for (uint seed = 1; seed <= 4; seed++)
                {
                    (bool won, string report) = Fight(level, stage, skill, seed);
                    output.WriteLine(report);
                    average += won && skill == BotSkill.Average ? 1 : 0;
                    good += won && skill == BotSkill.Good ? 1 : 0;
                }
            }

            output.WriteLine($"== {stage.Name}: average {average} of 4, good {good} of 4.");
            stagesWon += average >= 1 && good >= 3 ? 1 : 0;
        }

        Assert.True(stagesWon == Stages.Length, $"Only {stagesWon} of {Stages.Length} stages were got through once in four by the average bot and three times in four by the good one: see the output.");
    }

    /// <summary>
    /// A player who does the whole mission against everyone: walks the way, stops and shoots whenever
    /// anyone is in sight, and works each thing in turn. It takes no cover and never falls back.
    /// </summary>
    private sealed class Boarder(GameSim sim, BotSkill skill, uint seed)
    {
        private readonly FighterBot _bot = new(sim, skill, seed, weapon: sim.Weapons.SlotOf(Arsenal.KriegQuiet.Id) + 1);
        private long _steps;
        private bool _armed;

        /// <summary>Where it had got to when it stopped: the last thing it set out to do.</summary>
        public string Doing { get; private set; } = "starting";

        public bool Alive => !sim.PlayerDead;

        private void Step(PlayerCommand command)
        {
            sim.Step(command, FighterBot.Step);
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
        }

        /// <summary>How far off someone in plain sight is still worth stopping for, in metres: further than the crew see in this rain, and no further than a rifle tells.</summary>
        private const float FightWithin = 34f;

        /// <summary>Whether anyone who could fight is in plain sight and near enough to be worth stopping for.</summary>
        private bool Threatened()
        {
            foreach (GuardState guard in sim.Guards.All)
            {
                if (guard.Def.Dummy || guard.Mind is GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve)
                {
                    continue;
                }

                Vector3 chest = sim.Figures.States[guard.Figure].Position + Vector3.UnitY * 1.15f;
                if (Vector3.Distance(chest, sim.ViewEye) < FightWithin && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>One step of fighting if anyone is in sight. True if it was taken.</summary>
        private bool Fought()
        {
            if (_armed && !Threatened())
            {
                return false;
            }

            _armed = true;
            Step(_bot.Next());
            return true;
        }

        /// <summary>Walks through each point in turn, fighting on the way. False if it died or stuck fast.</summary>
        public bool Go(string doing, params (float X, float Z)[] way)
        {
            Doing = doing;
            int next = 0;
            float stuck = 0f;
            Vector3 last = sim.Player.Position;
            for (int i = 0; i < 180 * 60 && Alive && next < way.Length; i++)
            {
                if (Fought())
                {
                    continue;
                }

                Vector2 to = new Vector2(way[next].X, way[next].Z) - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                if (to.Length() < 0.35f)
                {
                    next++;
                    continue;
                }

                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                CommandButtons buttons = CommandButtons.None;
                int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && ++_steps % 20 == 0)
                {
                    buttons |= CommandButtons.Use;
                }

                Step(new PlayerCommand(MathF.Abs(off) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.25f, 0.25f), -sim.Player.Pitch * 0.2f, buttons));
                stuck = Vector3.Distance(last, sim.Player.Position) < 0.002f ? stuck + FighterBot.Step : 0f;
                last = sim.Player.Position;
                if (stuck > 3f)
                {
                    // Pushed off the way in a fight and caught on a corner: back a point and come again.
                    next = Math.Max(0, next - 1);
                    stuck = 0f;
                }
            }

            return Alive && next >= way.Length;
        }

        /// <summary>Turns to a point at a height above the feet and holds Use until something is so, fighting if interrupted.</summary>
        public bool Work(string doing, float x, float z, float height, Func<bool> until, float seconds = 30f)
        {
            Doing = doing;
            for (int i = 0; i < seconds * 60 && Alive && !until(); i++)
            {
                if (Fought())
                {
                    continue;
                }

                Vector3 to = Vector3.Normalize(new Vector3(x, sim.Player.Position.Y + height, z) - sim.ViewEye);
                float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), pitch = MathF.Asin(Math.Clamp(to.Y, -1f, 1f)) - sim.Player.Pitch;
                bool facing = MathF.Abs(yaw) < 0.01f && MathF.Abs(pitch) < 0.01f;
                Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), facing ? CommandButtons.Use : CommandButtons.None));
            }

            return Alive && until();
        }

        /// <summary>Waits, fighting, until something is so.</summary>
        public bool Wait(string doing, Func<bool> until, float seconds = 20f)
        {
            Doing = doing;
            for (int i = 0; i < seconds * 60 && Alive && !until(); i++)
            {
                if (!Fought())
                {
                    Step(PlayerCommand.Idle);
                }
            }

            return Alive && until();
        }
    }

    /// <summary>The whole mission against everyone. Says how far it got.</summary>
    private static (bool Done, string Report) Board(Level level, BotSkill skill, uint seed)
    {
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        Boarder bot = new(sim, skill, seed);
        (float X, float Z) Lies(Vector3 at) => (at.X, at.Z);
        int key = Enumerable.Range(0, level.Def.Items.Count).First(i => level.Def.Items[i].Id == Freighter.BridgeKey);
        bool Device(string id) => sim.Devices.Status[FreighterRun.Device(level, id)].Opened;
        bool Unlocked(Vector2 at, float y) => !sim.State.DoorLocked[FreighterRun.Door(level, at, y + 1f)];

        bool done = bot.Go("the foredeck", FreighterPlayTests.ToTheBosun)
            && bot.Wait("the foredeck's fight", () => sim.Devices.Card >= CardLevel.Blue || sim.Devices.LooseCards.Count > 0, 40f)
            && (sim.Devices.Card >= CardLevel.Blue || bot.Go("the bosun's card", Lies(sim.Devices.LooseCards[0].Position)))
            && bot.Go("the companion's reader", (18.3f, 7.4f))
            && bot.Work("the companion's reader", 19f, 7.4f, 1.3f, () => Device(Freighter.CompanionReader))
            && bot.Go("the companion", FreighterPlayTests.DownTheCompanion)
            && bot.Go("the first hold", FreighterPlayTests.ThroughTheFirstHold)
            && bot.Go("the second hold", FreighterPlayTests.ToTheGear)
            && bot.Work("the hatch gear", Freighter.CargoX - 0.34f, 4f, 1.2f, () => sim.Mission.StateOf("hatch") == ObjectiveState.Done)
            && bot.Go("the hatch", FreighterPlayTests.UpTheHatch)
            && bot.Go("the deck cargo", FreighterPlayTests.OverTheCargo)
            && bot.Work("the gangway's winch", 94.56f, 5f, 0.9f, () => sim.Mission.StateOf("gangway") == ObjectiveState.Done)
            && bot.Wait("the gangway coming down", () => Unlocked(Freighter.GangwayGate, Freighter.UpperY))
            && bot.Go("the gangway", FreighterPlayTests.OverTheGangway)
            && bot.Go("the engine room", FreighterPlayTests.ToTheMaster[..^1])
            && bot.Wait("the engine room's fight", () => sim.Devices.Keys.Contains(Freighter.BridgeKey) || sim.Devices.ItemPosition(key) != level.Def.Items[key].Position, 40f)

            // It may fall against the casing, where nobody can stand on the very spot: near enough to have it is enough.
            && (sim.Devices.Keys.Contains(Freighter.BridgeKey) || bot.Go("the master's key", (105.3f, 8f), Lies(sim.Devices.ItemPosition(key))) || sim.Devices.Keys.Contains(Freighter.BridgeKey))
            && bot.Go("back to the platform", (105.3f, 8f))
            && bot.Go("the starboard casing and the stair", FreighterPlayTests.ToTheBridgeDoor)
            && bot.Work("the bridge's lock", 110.33f, 9.5f, 1.3f, () => Device(Freighter.BridgeLock))
            && bot.Go("the bridge", (111.3f, 10.3f), (109.2f, 10.3f), (106.2f, 10f), (105.5f, 9.5f))
            && bot.Work("the telegraph", 104.63f, 9.5f, 1f, () => sim.Mission.StateOf("engines") == ObjectiveState.Done)
            && bot.Go("the boat deck", FreighterPlayTests.ToTheFalls)
            && bot.Work("the falls", 119.4f, 14.53f, 1.2f, () => sim.Mission.StateOf("boat") == ObjectiveState.Done)
            && bot.Wait("the boat going down", () => Unlocked(Freighter.BoatGate, Freighter.UpperY))
            && bot.Go("the ladder", FreighterPlayTests.DownToTheBoat)
            && bot.Wait("the boat", () => sim.Mission.Outcome == MissionOutcome.Complete, 3f);

        int down = sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown);
        return (done, $"{skill.Name} #{seed}: {(done ? "away in the boat" : bot.Alive ? "stopped at" : "died at")} {bot.Doing}, {sim.Seconds:0} s, {down} down, health {sim.Vitals.Health:0}, armour {sim.Vitals.Armour:0}, at {sim.Player.Position:0.0}, key at {sim.Devices.ItemPosition(key):0.0}, near {string.Join(' ', sim.Guards.All.Where(guard => Vector3.Distance(sim.Figures.States[guard.Figure].Position, sim.Player.Position) < 4f).Select(guard => $"{guard.Id} {guard.Mind} {sim.Figures.States[guard.Figure].Position:0.0}"))}.");
    }

    [Fact]
    public void TheWholeShip_FromBowToBoat_AgainstEveryone_OnAgent()
    {
        // For the record, and for the one thing it can show: that nothing but the crew stops a player
        // who fights the length of her. It takes no cover and picks up no vest, so that it finishes
        // at all on Agent says the numbers are not too many (Gavin, 25 Dec 2026: "about forty is plenty").
        Level level = FreighterTests.Build();
        int away = 0, runs = 0;
        HashSet<string> stoppedAt = [];
        foreach (BotSkill skill in (BotSkill[])[BotSkill.Average, BotSkill.Good])
        {
            for (uint seed = 1; seed <= 3; seed++)
            {
                (bool done, string report) = Board(level, skill, seed);
                output.WriteLine(report);
                away += done ? 1 : 0;
                runs++;
                if (!done)
                {
                    stoppedAt.Add(report);
                }
            }
        }

        output.WriteLine($"== away in the boat {away} times in {runs}.");
        Assert.DoesNotContain(stoppedAt, report => report.Contains("stopped at", StringComparison.Ordinal));
        Assert.True(away >= 1, "Nobody who fought the length of her got away: see the output.");
    }

    [Fact]
    public void NoRail_CanBeHoppedOver_ToGetRoundAStage()
    {
        // What a stranger tries first: over the storm chain onto the well deck and along it past both
        // holds; over the side; back onto the well deck from the deck cargo.
        Level level = FreighterTests.Build();
        (string What, Vector3 From, (float X, float Z) To, Func<Vector3, bool> Past)[] tries =
        [
            ("the well deck from the foredeck, port side", new Vector3(28f, Freighter.MainY, 2.5f), (34f, 2.5f), at => at.X > Freighter.WellX + 0.4f),
            ("the well deck from the foredeck, starboard side", new Vector3(28f, Freighter.MainY, 13.5f), (34f, 13.5f), at => at.X > Freighter.WellX + 0.4f),
            ("the sea from the foredeck", new Vector3(20f, Freighter.MainY, 1.5f), (20f, -3f), at => at.Z < -0.3f),
            ("the well deck from the deck cargo", new Vector3(68f, Freighter.MainY, 5f), (62f, 5f), at => at.X < Freighter.CargoX - 0.4f),
        ];
        foreach ((string what, Vector3 from, (float x, float z), Func<Vector3, bool> past) in tries)
        {
            GameSim sim = FreighterTests.Quiet(level, at: from);
            WalkerBot bot = new(sim);
            bot.WalkTo(x, z, hop: true, seconds: 6f);
            output.WriteLine($"{what}: ended at {sim.Player.Position} in {bot.Room}.");
            Assert.False(past(sim.Player.Position), $"A hop gets you to {what}: at {sim.Player.Position} in {bot.Room}.");
        }
    }
}
